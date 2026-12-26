global using CommunityToolkit.Mvvm.ComponentModel;
global using CommunityToolkit.Mvvm.Input;
using System.Text.Json;
namespace ApexPost.Branch;

// Application-specific screen state; notification and commands are Toolkit-generated.
public abstract partial class Screen(IShipmentDataService service) : ObservableObject
{
    protected IShipmentDataService Data { get; } = service;
    [ObservableProperty] public partial string Message { get; set; } = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Ready)), NotifyCanExecuteChangedFor(nameof(LoadCommand))]
    public partial bool IsBusy { get; set; }
    public bool Ready => !IsBusy;
    [ObservableProperty, NotifyPropertyChangedFor(nameof(CanRetry))] public partial bool RetryAvailable { get; set; }
    public bool CanRetry => RetryAvailable;
    private Func<Task>? retry;
    protected virtual Task LoadCore() => Task.CompletedTask;
    [RelayCommand(CanExecute = nameof(Ready), AllowConcurrentExecutions = false)]
    private Task Load() => Run(LoadCore);
    [RelayCommand] private Task Retry() => retry is null ? Task.CompletedTask : Run(retry);
    protected virtual void Validation(string field, string value) => Message += " " + value;
    protected async Task Run(Func<Task> work, bool retryOnNetworkFailure = true)
    {
        if (IsBusy) return;
        var generation = App.Generation;
        IsBusy = true; Message = ""; RetryAvailable = false; retry = null;
        try { await work(); }
        catch (ApiException ex)
        {
            if (ex.StatusCode == 401 && this is not LoginModel)
            {
                if (generation == App.Generation) App.LogOut("Session expired");
                return;
            }
            Message = ex.StatusCode switch
            {
                400 => "Check the input fields.", 401 => "Incorrect username or password.",
                403 => "You don't have permission.", 404 => "Shipment not found.",
                409 => "Shipment conflict. Check tracking number and status.",
                429 => "Too many attempts. Try again later.", _ => $"Server returned {ex.StatusCode}."
            };
            try
            {
                var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                var problem = JsonSerializer.Deserialize<ProblemDetails>(ex.Response ?? "{}", options);
                Message = problem?.Detail ?? Message;
                if (ex.StatusCode == 400)
                {
                    var fields = JsonSerializer.Deserialize<ValidationProblemDetails>(ex.Response ?? "{}", options);
                    if (fields?.Errors != null)
                        foreach (var pair in fields.Errors) Validation(pair.Key.Split('.').Last(), string.Join(" ", pair.Value));
                }
            }
            catch (JsonException) { }
        }
        catch (DeviceOperationException ex) { Message = ex.Message; }
        catch (OperationCanceledException) { Message = "Operation cancelled or timed out."; }
        catch (Exception ex) when (ex is HttpRequestException or IOException)
        {
            Message = "Cannot complete the request. Check the connection and verify changes before retrying.";
            if (retryOnNetworkFailure) { retry = work; RetryAvailable = true; }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex.GetType().Name);
            Message = "Unable to finish this operation. Please try again.";
        }
        finally { IsBusy = false; }
    }
    [RelayCommand] private Task Back() => Shell.Current.GoToAsync("..");
    [RelayCommand] private void OpenSettings() { try { AppInfo.Current.ShowSettingsUI(); } catch { Message = "Open device Settings manually."; } }
}
