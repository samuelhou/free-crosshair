using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace FreeCrosshair
{
    /// <summary>
    /// Explorer remembers a view for every folder; image folders are often stuck on Details.
    /// On Windows 11 the file dialog's ViewControl button cycles its view. A background UI
    /// Automation worker reads the accessible view name, clicks ViewControl, waits until the
    /// name actually changes, and repeats until "大图标" / "Large icons" is active.
    /// It runs off the UI thread so its waits never freeze the dialog.
    /// </summary>
    internal sealed class FileDialogViewAutomation : IDisposable
    {
        private static readonly string[] LargeIconNames = { "大图标", "Large icons" };

        private static readonly HashSet<string> KnownViewNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "超大图标", "大图标", "中等图标", "小图标", "列表", "详细信息", "平铺", "内容",
            "Extra large icons", "Large icons", "Medium icons", "Small icons", "List", "Details", "Tiles", "Content"
        };

        private readonly uint uiThreadId;
        private readonly Thread worker;
        private volatile bool cancel;

        public FileDialogViewAutomation(uint uiThreadId)
        {
            this.uiThreadId = uiThreadId;
            worker = new Thread(Run);
            worker.IsBackground = true;
            worker.Name = "FreeCrosshair picker view";
            worker.Start();
        }

        public void Dispose()
        {
            cancel = true;
            try { worker.Join(600); } catch { }
        }

        private static bool IsLargeIcon(string name)
        {
            return Array.IndexOf(LargeIconNames, name) >= 0;
        }

        private static AutomationElement GetViewControl(IntPtr dialog)
        {
            AutomationElement root = AutomationElement.FromHandle(dialog);
            if (root == null) return null;
            return root.FindFirst(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.AutomationIdProperty, "ViewControl"));
        }

        private static string GetViewName(IntPtr dialog)
        {
            try
            {
                AutomationElement view = GetViewControl(dialog);
                return view == null ? null : (view.Current.Name ?? "");
            }
            catch (ElementNotAvailableException)
            {
                return null;
            }
        }

        private void Run()
        {
            int idleRounds = 0;
            while (!cancel)
            {
                IntPtr dialog = FileDialogViewHelper.FindDialogWindow(uiThreadId);
                if (dialog == IntPtr.Zero)
                {
                    if (++idleRounds > 150) return; // ~15 s, no dialog opened
                    Thread.Sleep(100);
                    continue;
                }
                idleRounds = 0;

                try
                {
                    string viewName = GetViewName(dialog);
                    if (viewName == null)
                    {
                        Thread.Sleep(150);
                        continue;
                    }
                    if (IsLargeIcon(viewName)) return;
                    if (viewName.Length > 0 && !KnownViewNames.Contains(viewName)) return;

                    AutomationElement view = GetViewControl(dialog);
                    if (view == null)
                    {
                        Thread.Sleep(150);
                        continue;
                    }
                    object patternObject;
                    if (!view.TryGetCurrentPattern(InvokePattern.Pattern, out patternObject)) return;
                    ((InvokePattern)patternObject).Invoke();

                    // Do not click again until the accessible name reflects the new view.
                    for (int i = 0; i < 14 && !cancel; i++)
                    {
                        Thread.Sleep(150);
                        if (!NativeMethods.IsWindowVisible(dialog)) return;
                        string changed = GetViewName(dialog);
                        if (changed == null) break;
                        if (changed != viewName)
                        {
                            break;
                        }
                    }
                }
                catch (ElementNotAvailableException)
                {
                    return;
                }
                catch (Exception)
                {
                    Thread.Sleep(250);
                }
            }
        }
    }

    internal static class FileDialogViewHelper
    {
        public static IntPtr FindDialogWindow(uint uiThreadId)
        {
            IntPtr found = IntPtr.Zero;
            NativeMethods.EnumThreadWindows(uiThreadId, delegate(IntPtr top, IntPtr unused)
            {
                if (!NativeMethods.IsWindowVisible(top)) return true;
                StringBuilder className = new StringBuilder(64);
                NativeMethods.GetClassName(top, className, className.Capacity);
                if (string.Equals(className.ToString(), "#32770", StringComparison.Ordinal))
                {
                    found = top;
                    return false;
                }
                return true;
            }, IntPtr.Zero);
            return found;
        }
    }
}
