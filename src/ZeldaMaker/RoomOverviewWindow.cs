using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Automation;

namespace ZeldaMaker;

// Standard WPF selection control: the overview represents room coordinates,
// not a claim that every room is reachable from its geometric neighbor.
internal sealed class RoomOverviewWindow : Window
{
    private readonly ListBox rooms;
    public int SelectedRoom { get; private set; }

    public RoomOverviewWindow(int current)
    {
        Title="Overworld room overview";
        Owner=null;
        Width=720; Height=680; MinWidth=460; MinHeight=400;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var panel=new DockPanel { Margin=new Thickness(16) };
        var hint=new TextBlock { Text="Select an overworld room (hexadecimal). Grid position is not a gameplay route.",
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10) };
        DockPanel.SetDock(hint,Dock.Top); panel.Children.Add(hint);
        var actions=new StackPanel { Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,
            Margin=new Thickness(0,12,0,0) };
        var open=new Button { Content="_Open room",IsDefault=true,Padding=new Thickness(14,6,14,6) };
        open.Click+=(_,_)=>AcceptSelection();
        var cancel=new Button { Content="Cancel",IsCancel=true,Padding=new Thickness(14,6,14,6),
            Margin=new Thickness(8,0,0,0) };
        actions.Children.Add(open);actions.Children.Add(cancel);
        DockPanel.SetDock(actions,Dock.Bottom);panel.Children.Add(actions);
        var factory=new FrameworkElementFactory(typeof(UniformGrid));
        factory.SetValue(UniformGrid.ColumnsProperty,16);
        rooms=new ListBox { ItemsPanel=new ItemsPanelTemplate(factory),
            HorizontalContentAlignment=HorizontalAlignment.Stretch,
            SelectionMode=SelectionMode.Single };
        AutomationProperties.SetName(rooms,"Overworld room coordinates");
        for(int slot=0;slot<256;slot++)
        {
            var item=new ListBoxItem { Content=slot.ToString("X2"),Tag=slot,Padding=new Thickness(4),
                HorizontalContentAlignment=HorizontalAlignment.Center };
            AutomationProperties.SetName(item,$"Room {slot:X2}");
            rooms.Items.Add(item);
        }
        rooms.SelectedIndex=current;
        rooms.MouseDoubleClick+=(_,e)=>{ if(e.OriginalSource is DependencyObject source &&
            ItemsControl.ContainerFromElement(rooms,source) is ListBoxItem) AcceptSelection(); };
        rooms.PreviewKeyDown+=(_,e)=>
        {
            if(e.Key==Key.Enter) { AcceptSelection();e.Handled=true; }
            else if(e.Key is Key.Up or Key.Down or Key.Left or Key.Right)
            {
                var direction=e.Key switch { Key.Up=>ZeldaMaker.Core.CardinalDirection.North,
                    Key.Down=>ZeldaMaker.Core.CardinalDirection.South,Key.Left=>ZeldaMaker.Core.CardinalDirection.West,
                    _=>ZeldaMaker.Core.CardinalDirection.East };
                if(ZeldaMaker.Core.OverworldNavigation.TryAdjacent(rooms.SelectedIndex,direction,out int next))
                { rooms.SelectedIndex=next; rooms.ScrollIntoView(rooms.SelectedItem);
                    ((ListBoxItem)rooms.SelectedItem).Focus(); }
                e.Handled=true;
            }
        };
        panel.Children.Add(rooms);
        Content=panel;
        Loaded+=(_,_)=>{rooms.ScrollIntoView(rooms.SelectedItem);((ListBoxItem)rooms.SelectedItem).Focus();};
    }

    private void AcceptSelection()
    {
        if(rooms.SelectedItem is not ListBoxItem { Tag:int slot }) return;
        SelectedRoom=slot;DialogResult=true;
    }
}
