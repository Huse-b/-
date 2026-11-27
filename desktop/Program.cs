using System;
using System.Threading;
using System.Windows.Forms;

namespace WhaleGirl
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Mutex singleInstance = null;
            bool ownsMutex = false;
            try
            {
                NativeMethods.EnableDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                bool createdNew;
                singleInstance = new Mutex(true, "Local\\WhaleGirl.Desktop", out createdNew);
                ownsMutex = createdNew;
                if (!createdNew)
                {
                    MessageBox.Show("小鲸已经在运行。请查看通知区域托盘；Ctrl+Alt+W 可以切换鼠标穿透，双击托盘可找回桌宠。",
                        "Deepseek Chan · 小鲸", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                using (PetForm pet = new PetForm()) Application.Run(pet);
            }
            catch (Exception error)
            {
                MessageBox.Show("小鲸无法继续运行：\n" + error.Message
                    + "\n\n请确认 EXE 旁有 skins\\deepseek-chan\\skin.json 及全部 640×640 PNG 图层。",
                    "Deepseek Chan · 小鲸", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (singleInstance != null)
                {
                    if (ownsMutex)
                    {
                        try { singleInstance.ReleaseMutex(); }
                        catch (ApplicationException) { }
                    }
                    singleInstance.Dispose();
                }
            }
        }
    }
}
