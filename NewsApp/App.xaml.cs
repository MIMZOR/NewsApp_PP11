using System.Configuration;
using System.Data;
using System.Windows;
using NewsApp.Models;

namespace NewsApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            AppDbContext.InitializeDatabase();
        }
    }
}
