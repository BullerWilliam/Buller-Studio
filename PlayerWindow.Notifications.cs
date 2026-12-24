using System.Windows;
using System.Windows.Controls;

namespace BullerStudio;

public partial class PlayerWindow
{
    private void RefreshLocalGameNotification()
    {
        var view=runtime?.GetLocalGuiNotification();
        LocalNotificationOverlay.IsEnabled=!isPaused;
        if(view is null)
        {
            localDisplayedNotificationId=null;
            LocalNotificationOverlay.Visibility=Visibility.Collapsed;
            LocalNotificationButtons.Children.Clear();
            return;
        }
        if(localDisplayedNotificationId!=view.Id)
        {
            localDisplayedNotificationId=view.Id;
            LocalNotificationTitle.Text=view.Title;
            LocalNotificationText.Text=view.Text;
            LocalNotificationButtons.Children.Clear();
            for(var i=0;i<view.Buttons.Count;i++)
            {
                var index=i;
                var definition=view.Buttons[i];
                var button=new Button
                {
                    Content=definition.Text,
                    FontWeight=definition.ButtonType=="Primary"?FontWeights.SemiBold:FontWeights.Normal,
                    HorizontalContentAlignment=HorizontalAlignment.Center,
                    Padding=new Thickness(8,4,8,4),Margin=new Thickness(0,4,0,0)
                };
                button.Click+=(_,_) =>
                {
                    if(runtime?.ActivateLocalGuiNotificationButton(view.Id,index)==true)
                        RefreshLocalGameNotification();
                    GameViewport.Focus();
                };
                LocalNotificationButtons.Children.Add(button);
            }
            LocalNotificationOverlay.Visibility=Visibility.Visible;
        }
        runtime?.MarkLocalGuiNotificationDisplayed(view.Id);
    }

    private void LocalNotificationClose_Click(object sender,RoutedEventArgs e)
    {
        if(localDisplayedNotificationId is { } id && runtime?.DismissLocalGuiNotification(id)==true)
            RefreshLocalGameNotification();
        GameViewport.Focus();
        e.Handled=true;
    }
}
