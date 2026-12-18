using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Text.Json;
namespace ApexPost.Branch;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new(name));
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        Notify(name);
        return true;
    }
}

public class RelayCommand(Action<object?> run, Func<bool>? allowed = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    public virtual bool CanExecute(object? parameter) => allowed?.Invoke() ?? true;
    public virtual void Execute(object? parameter)
    {
        if (CanExecute(parameter)) run(parameter);
    }
}

public sealed class AsyncRelayCommand(Func<object?, Task> action, Func<bool> allowed)
    : RelayCommand(_ => { }, allowed)
{
    private bool running;
    public override bool CanExecute(object? parameter) => !running && base.CanExecute(parameter);
    public override async void Execute(object? parameter)
    {
        if (!CanExecute(parameter)) return;
        running = true;
        RaiseCanExecuteChanged();
        try { await action(parameter); }
        finally { running = false; RaiseCanExecuteChanged(); }
    }
}

public abstract class Screen(IShipmentDataService service) : ObservableObject
{
    protected readonly IShipmentDataService Data = service;
    private readonly List<AsyncRelayCommand> commands = [];
    private string message = "";
    private bool busy;
    private Action? retry;
    public string Message { get => message; protected set => SetProperty(ref message, value); }
    public bool IsBusy { get => busy; private set { SetProperty(ref busy, value); Notify(nameof(Ready)); Recheck(); } }
    public bool Ready => !IsBusy;
    public bool CanRetry => retry != null;
    public RelayCommand Retry => new(_ => retry?.Invoke());
    public AsyncRelayCommand? Load { get; protected set; }
    protected void Recheck() => commands.ForEach(c => c.RaiseCanExecuteChanged());
    protected virtual void Validation(string field, string value) => Message += " " + value;

    protected AsyncRelayCommand CommandFor(Func<object?, Task> work, Func<bool>? allowed = null)
    {
        AsyncRelayCommand command = null!;
        command = new(async parameter =>
        {
            var session = App.Generation;
            IsBusy = true;
            Message = "";
            retry = null;
            Notify(nameof(CanRetry));
            try { await work(parameter); }
            catch (ApiException ex)
            {
                if (ex.StatusCode == 401 && this is not LoginModel)
                {
                    if (session == App.Generation) App.LogOut("Session expired");
                    return;
                }
                ProblemDetails? problem = null;
                ValidationProblemDetails? fields = null;
                try
                {
                    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
                    problem = JsonSerializer.Deserialize<ProblemDetails>(ex.Response ?? "{}", options);
                    if (ex.StatusCode == 400)
                        fields = JsonSerializer.Deserialize<ValidationProblemDetails>(ex.Response ?? "{}", options);
                }
                catch (JsonException) { }
                Message = ex.StatusCode switch
                {
                    400 => problem?.Detail ?? "Check the highlighted fields.",
                    401 => "Incorrect user or development key.",
                    403 => "You don't have permission.",
                    404 => "Shipment not found.",
                    409 => problem?.Detail ?? problem?.Title ?? "Shipment conflict. Check the tracking number and status.",
                    429 => "Too many attempts. Try again later.",
                    _ => $"Server returned {ex.StatusCode}. Please refresh."
                };
                if (fields?.Errors != null)
                    foreach (var pair in fields.Errors)
                        Validation(pair.Key.Split('.').Last(), string.Join(" ", pair.Value));
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException)
            {
                Message = "Can't reach the server. Check the connection. Verify any changes before retrying.";
                retry = () => command.Execute(parameter);
                Notify(nameof(CanRetry));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.GetType().Name);
                Message = "Unable to finish. Refresh and try again.";
            }
            finally { IsBusy = false; }
        }, () => !IsBusy && (allowed?.Invoke() ?? true));
        commands.Add(command);
        return command;
    }
}