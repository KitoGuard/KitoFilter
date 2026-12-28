using Platform.ManagementPanel;
using Xunit;

namespace Platform.ControlPlane.Tests;

public class PanelLifecycleTests
{
    [Fact]
    public void DisposedCmpCannotReopenAListener()
    {
        var panel=new ManagementPanelPlugin();Assert.False(panel.IsListening);panel.Dispose();panel.Dispose();
        Assert.Throws<ObjectDisposedException>(()=>panel.OnEnable());Assert.False(panel.IsListening);
    }
    [Fact]
    public void CmpStatusCommandIsReadOnlyAndReportsActualListenerState()
    {
        using var panel=new ManagementPanelPlugin();var status=Assert.Single(panel.RegisterCommands());
        Assert.Equal("status",status.GetName());status.Execute([]);Assert.False(panel.IsListening);
    }
}
