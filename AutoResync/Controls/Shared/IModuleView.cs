using System.Threading.Tasks;

namespace AutoResync.Controls.Shared
{
    /// <summary>
    /// Lightweight lifecycle contract implemented by Designer-compatible module UserControls
    /// so MainForm can refresh data asynchronously without inheriting an abstract base class.
    /// </summary>
    public interface IModuleView
    {
        Task RefreshDataAsync();
    }
}
