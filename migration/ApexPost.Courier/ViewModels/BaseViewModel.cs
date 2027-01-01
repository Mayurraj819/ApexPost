using CommunityToolkit.Mvvm.ComponentModel;

namespace ApexPost.Courier.Migrated.ViewModels;
public class BaseViewModel : ObservableObject
{
    private bool isBusy;
    private string title = "";
    public bool IsBusy { get => isBusy; set => SetProperty(ref isBusy, value); }
    public string Title { get => title; protected set => SetProperty(ref title, value); }
}
