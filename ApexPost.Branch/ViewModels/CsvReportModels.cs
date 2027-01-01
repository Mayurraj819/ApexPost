using System.Globalization;
using System.Text;
using CommunityToolkit.Maui.Storage;
namespace ApexPost.Branch;
public sealed partial class CsvImportModel(IShipmentDataService service) : Screen(service)
{
    private List<CsvRow> rows=[];
    public ObservableCollection<CsvGroup> Groups { get; }=[];
    [ObservableProperty] public partial string FileName { get; set; }="No CSV selected";
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(ImportCommand))] public partial int ReadyCount { get; set; }
    [ObservableProperty] public partial int Processed { get; set; }
    [ObservableProperty] public partial int Total { get; set; }
    [ObservableProperty] public partial int Succeeded { get; set; }
    [ObservableProperty] public partial int Failed { get; set; }
    [ObservableProperty] public partial double Progress { get; set; }
    [ObservableProperty] public partial string Result { get; set; }="Select a file to preview.";
    [RelayCommand] private Task Pick() => Run(async () =>
    {
        var types=new FilePickerFileType(new Dictionary<DevicePlatform,IEnumerable<string>>
        {
            // Android file providers can omit or misreport the MIME type.
            // Validate the file extension and CSV contents after selection.
            [DevicePlatform.Android]=["*/*"],
            [DevicePlatform.WinUI]=[".csv"]
        });
        var file=await FilePicker.Default.PickAsync(new PickOptions { PickerTitle="Select shipment CSV", FileTypes=types });
        if(file is null) return;
        if(!file.FileName.EndsWith(".csv",StringComparison.OrdinalIgnoreCase)) throw new DeviceOperationException("Choose a .csv file.");
        await using var stream=await file.OpenReadAsync();
        if (stream.CanSeek && stream.Length > 2_000_000) throw new DeviceOperationException("CSV must be smaller than 2 MB.");
        rows=CsvOperations.Parse(stream); FileName=file.FileName;
        Groups.Clear();
        foreach(var group in rows.GroupBy(x=>x.Valid?"Valid rows":"Invalid rows").OrderByDescending(x=>x.Key)) Groups.Add(new(group.Key,group));
        ReadyCount=rows.Count(x=>x.Valid); Total=ReadyCount; Processed=Succeeded=Failed=0; Progress=0;
        Result=$"{ReadyCount} valid · {rows.Count-ReadyCount} invalid";
    },false);
    private bool CanImport()=>ReadyCount>0;
    [RelayCommand(CanExecute = nameof(CanImport), IncludeCancelCommand = true, AllowConcurrentExecutions = false)]
    private Task Import(CancellationToken ct)=>Run(async () =>
    {
        var pending=rows.Where(x=>x.Valid && x.State=="Ready").ToArray();
        Total=pending.Length; Processed=Succeeded=Failed=0; Progress=0;
        try
        {
            foreach(var row in pending)
            {
                ct.ThrowIfCancellationRequested();
                row.State="Importing";
                try
                {
                    await Data.Save(row.Shipment!,false,ct);
                    row.State="Queued"; row.ReasonText="Saved locally; see Outbox for server result."; Succeeded++;
                }
                catch(ApiException ex) when(ex.StatusCode is 400 or 409)
                {
                    row.State=$"HTTP {ex.StatusCode}"; row.ReasonText=ex.StatusCode==409?"Existing tracking number (conflict).":"API validation failed (HTTP 400)."; Failed++;
                }
                catch(Exception ex) when (ex is OperationCanceledException || ct.IsCancellationRequested)
                {
                    row.State="Verify";
                    row.ReasonText="Cancelled during request; check API before retrying.";
                    throw new OperationCanceledException("Import cancelled during a shipment request.", ex, ct);
                }
                catch(Exception ex)
                {
                    row.State=ex is ApiException api?$"HTTP {api.StatusCode}":"Verify";
                    row.ReasonText="Import stopped; verify shipment before retrying."; Failed++; throw;
                }
                Processed++; Progress=Total==0?0:(double)Processed/Total;
                Result=$"{Processed} of {Total} processed · {Succeeded} queued · {Failed} failed";
            }
        }
        finally
        {
            ReadyCount=rows.Count(x=>x.Valid && x.State=="Ready");
            Result=$"{Processed} of {Total} processed · {Succeeded} queued · {Failed} failed · {ReadyCount} remaining";
            ImportCommand.NotifyCanExecuteChanged();
        }
    },false);
}
public sealed partial class DayReportModel(IShipmentDataService service) : Screen(service)
{
    public ObservableCollection<IntakeRecord> Records { get; }=[];
    public ObservableCollection<string> Summary { get; }=[];
    [ObservableProperty, NotifyCanExecuteChangedFor(nameof(ExportCommand))] public partial int Count { get; set; }
    [ObservableProperty] public partial string SavedFile { get; set; }="";
    protected override Task LoadCore()
    {
        Records.Clear(); Summary.Clear();
        foreach(var record in App.Offline.IntakeRecords().Where(x=>x.ReceivedAt.LocalDateTime.Date==DateTime.Today).OrderBy(x=>x.ReceivedAt)) Records.Add(record);
        foreach(var group in Records.GroupBy(x=>x.Condition)) Summary.Add($"{group.Key}: {group.Count()}");
        Count=Records.Count;
        return Task.CompletedTask;
    }
    private bool HasRecords()=>Count>0;
    [RelayCommand(CanExecute=nameof(HasRecords),AllowConcurrentExecutions=false,IncludeCancelCommand=true)]
    private Task Export(CancellationToken ct)=>Run(async ()=>
    {
        var csv=new StringBuilder("time,trackingNumber,condition,latitude,longitude,accuracyMetres,photo\r\n");
        foreach(var r in Records)
        {
            csv.AppendLine(string.Join(",",new[]{CsvOperations.Escape(r.ReceivedAt.ToString("O")),CsvOperations.Escape(r.TrackingNumber),CsvOperations.Escape(r.Condition),
                r.Fix?.Latitude.ToString("R",CultureInfo.InvariantCulture)??"",r.Fix?.Longitude.ToString("R",CultureInfo.InvariantCulture)??"",
                r.Fix?.Accuracy?.ToString("R",CultureInfo.InvariantCulture)??"",r.HasPhoto?"yes":"no"}));
        }
        using var stream=new MemoryStream(Encoding.UTF8.GetBytes(csv.ToString()));
        var result=await FileSaver.Default.SaveAsync($"apexpost-intake-{DateTime.Today:yyyy-MM-dd}.csv",stream,ct);
        if(!result.IsSuccessful) { SavedFile="Not saved: "+(result.Exception?.Message??"cancelled"); return; }
        SavedFile="Saved: "+result.FilePath;
    },false);
}
