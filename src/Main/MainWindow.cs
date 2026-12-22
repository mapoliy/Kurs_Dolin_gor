using Avalonia.Controls;

namespace KursachGame.Main;

public class MainWindow : Window
{
    public MainWindow()
    {
        Title = "Долина и Холм — визуальная новелла";
        Width = 1024;
        Height = 660;
        MinWidth = 800;
        MinHeight = 540;
        Content = new GameView();
    }
}
