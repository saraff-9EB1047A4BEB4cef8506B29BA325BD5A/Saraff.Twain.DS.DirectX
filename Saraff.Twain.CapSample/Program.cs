using System;
using System.Windows.Forms;

namespace Saraff.Twain.CapSample {

    internal static class Program {

        /// <summary>
        /// Главная точка входа для приложения.
        /// </summary>
        [STAThread]
        private static void Main() {
#if NET8_0_OR_GREATER
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
#endif
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, e) => MessageBox.Show(
                e.Exception?.ToString() ?? "Unknown error.",
                "Unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Application.Run(new Form1());
        }
    }
}
