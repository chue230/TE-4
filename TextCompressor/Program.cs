using System;
using System.Windows.Forms;
using TextCompressor.UI;

namespace TextCompressor
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Punto de entrada de la aplicación.
            Application.Run(new MainForm());
        }
    }
}
