// Wisp by @Matt-D333
// SPDX-License-Identifier: GPL-3.0-only
// Preserve the attribution in NOTICE under GPLv3 section 7(b).
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Automation.Provider;
using System.Windows.Forms;
using Verdict = WispDesktop.FieldGuard.Verdict;

namespace WispDesktop
{
    // A real, empty UIA editor. No window is shown or focused. Let Windows
    // marshal missing metadata exactly as it would from another application.
    [ComVisible(true)]
    public sealed class EmptyProvider : IRawElementProviderSimple
    {
        internal IntPtr window;
        internal volatile object flag;
        internal volatile ControlType role = ControlType.Edit;
        internal int queries;

        public ProviderOptions ProviderOptions
        {
            get {
                return ProviderOptions.ServerSideProvider;
            }
        }

        public IRawElementProviderSimple HostRawElementProvider
        {
            get {
                return AutomationInteropProvider.HostProviderFromHandle(window);
            }
        }

        public object GetPatternProvider(int id)
        {
            return null;
        }

        public object GetPropertyValue(int id)
        {
            if (id == AutomationElementIdentifiers.IsPasswordProperty.Id)
            {
                Interlocked.Increment(ref queries);
                return flag;
            }
            return id == AutomationElementIdentifiers.ControlTypeProperty.Id ? (object)role.Id : null;
        }
    }

    internal static class AutomationTests
    {
        sealed class Editor : Form
        {
            internal readonly EmptyProvider provider = new EmptyProvider();

            protected override void WndProc(ref Message msg)
            {
                if (msg.Msg == 0x003D && msg.LParam == (IntPtr)AutomationInteropProvider.RootObjectId)
                {
                    provider.window = Handle;
                    msg.Result = AutomationInteropProvider.ReturnRawElementProvider(Handle, msg.WParam,
                                                                                    msg.LParam, provider);
                    return;
                }
                base.WndProc(ref msg);
            }
        }

        static Verdict Expect(string name, Verdict actual, Verdict expected)
        {
            if (actual != expected)
                throw new InvalidOperationException(name + " expected " + expected + ", got " + actual);
            return actual;
        }

        static Verdict Observe(IntPtr handle)
        {
            return FieldGuard.InspectFocus(() => AutomationElement.FromHandle(handle), () => true);
        }

        // UI Automation calls back into the thread that owns the controls.
        // Pump only our synthetic fixtures and keep all UIA calls on an MTA.
        internal static void Run(string folder)
        {
            using (var icons = new ListView { LabelEdit = true })
            using (var edit = new Editor()) using (var plain = new TextBox()) using (
                var rich = new RichTextBox()) using (var secret = new TextBox {
                UseSystemPasswordChar = true
            }) using (var button = new Button()) using (var pane = new Panel())
            {
                icons.Items.Add("Synthetic icon");
                IntPtr list = icons.Handle;
                IntPtr h = edit.Handle, a = plain.Handle, b = rich.Handle, c = secret.Handle,
                       d = button.Handle, e = pane.Handle;
                var source = edit.provider;
                Exception failure = null;
                var outcomes = new System.Collections.Generic.Dictionary<string, Verdict>();
                var worker = new Thread(new ThreadStart(delegate {
                    try
                    {
                        Func<AutomationElement> read = () => AutomationElement.FromHandle(h);
                        source.flag = false;
                        outcomes["explicit false"] = Expect("explicit false", Observe(h), Verdict.Safe);
                        if (source.queries < 2 || !CaretLocator.AllowsGeometry(read(), read()))
                            throw new InvalidOperationException("Both UIA checks must reach the provider");
                        source.flag = true;
                        outcomes["explicit true"] = Expect("explicit true", Observe(h), Verdict.Password);
                        if (CaretLocator.AllowsGeometry(read(), read()))
                            throw new InvalidOperationException("Password geometry exposed");
                        source.flag = null;
                        outcomes["absent"] = Expect("absent", Observe(h), Verdict.Unknown);
                        if (CaretLocator.AllowsGeometry(read(), read()))
                            throw new InvalidOperationException("Missing-flag geometry exposed");
                        source.role = ControlType.Custom;
                        outcomes["custom"] = Expect("custom", Observe(h), Verdict.Unknown);
                        source.role = ControlType.ListItem;
                        outcomes["app list item"] = Expect("app list item", Observe(h), Verdict.Unknown);
                        var view = AutomationElement.FromHandle(list);
                        var item = view.FindFirst(TreeScope.Children,
                            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ListItem));
                        object value;
                        if (item == null || !item.TryGetCurrentPattern(ValuePattern.Pattern, out value))
                            throw new InvalidOperationException("Desktop fixture needs a renameable item");
                        outcomes["desktop icon"] = Expect("desktop icon",
                            FieldGuard.InspectFocus(() => item, () => true, list), Verdict.PointerOnly);
                        Expect("desktop background", FieldGuard.InspectFocus(() => view, () => true, list),
                               Verdict.PointerOnly);
                        Expect("different list", FieldGuard.InspectFocus(() => item, () => true, h),
                               Verdict.Unknown);
                        Expect("departed list", FieldGuard.InspectFocus(() => item, () => false, list),
                               Verdict.Unknown);
                        Expect("rename box", FieldGuard.InspectFocus(() => AutomationElement.FromHandle(a),
                               () => true, list), Verdict.Unknown);
                        source.flag = true;
                        Expect("protected desktop item", FieldGuard.InspectFocus(read, () => true, list),
                               Verdict.Password);
                        source.flag = false;
                        Expect("unrelated item", FieldGuard.InspectFocus(read, () => true, list),
                               Verdict.Unknown);
                        source.flag = null;
                        source.role = ControlType.Edit;
                        Expect("unknown desktop editor", FieldGuard.InspectFocus(read, () => true, list),
                               Verdict.Unknown);
                        source.flag = false;
                        int calls = 0;
                        outcomes["changed focus"] = Expect(
                            "changed focus",
                            FieldGuard.InspectFocus(
                                () => ++calls == 1 ? read() : AutomationElement.FromHandle(a), () => true),
                            Verdict.Unknown);
                        calls = 0;
                        outcomes["failed read"] = Expect("failed read", FieldGuard.InspectFocus(delegate {
                            if (++calls == 2)
                                throw new ElementNotAvailableException();
                            return read();
                        }, () => true), Verdict.Unknown);
                        outcomes["lost flag"] = Expect("lost flag", FieldGuard.InspectFocus(read, delegate {
                            source.flag = null;
                            return true;
                        }), Verdict.Unknown);
                        source.flag = false;
                        outcomes["became password"] =
                            Expect("became password", FieldGuard.InspectFocus(read, delegate {
                                source.flag = true;
                                return true;
                            }), Verdict.Password);
                        Expect("TextBox", Observe(a), Verdict.Safe);
                        Expect("RichTextBox", Observe(b), Verdict.Safe);
                        Expect("PasswordBox", Observe(c), Verdict.Password);
                        outcomes["Button"] = Expect("Button", Observe(d), Verdict.PointerOnly);
                        outcomes["Panel"] = Expect("Panel", Observe(e), Verdict.PointerOnly);
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                    }
                }));
                worker.IsBackground = true;
                worker.SetApartmentState(ApartmentState.MTA);
                worker.Start();
                var watch = Stopwatch.StartNew();
                while (worker.IsAlive && watch.Elapsed < TimeSpan.FromSeconds(45))
                {
                    Application.DoEvents();
                    Thread.Sleep(1);
                }
                if (!worker.Join(0))
                    throw new TimeoutException("Hidden UI Automation checks took too long");
                if (failure != null)
                    throw new InvalidOperationException("Hidden UI Automation check", failure);
                foreach (var entry in outcomes)
                    foreach (bool click in new[] { false, true })
                        TrayApp.CheckAutomation(folder, entry.Key, entry.Value, click);
            }
        }
    }

    internal sealed partial class TrayApp
    {
        internal static void CheckAutomation(string folder, string name, Verdict result, bool click)
        {
            FieldGuard.Request sent = null;
            var guard = new FieldGuard(q => sent = q);
            string path = Path.Combine(folder, "uia-" + Guid.NewGuid().ToString("N") + ".txt");
            try
            {
                var mouse = new Buttons(false, on => true, on => true);
                using (var app = new TrayApp(path, new Rhythm(on => true, k => 0), mouse, guard))
                {
                    IntPtr top = (IntPtr)42, child = (IntPtr)43;
                    app.newLetters.Checked = app.interactions.Effects[6].Checked = false;
                    app.options.sound.Checked = app.options.keys.Checked = true;
                    app.Destination(top, .01, false, false);
                    app.chargeDisplay.Simulate(.02, 4);
                    var keptLayout = app.inlay.SeedLayout();
                    var data = new InputFrame { pulses = 2, activity = true, wheel = 120, primary = click };
                    if (!app.options.Enabled || app.Approve(top, child, false, .03, ref data) ||
                        sent == null || data.Any)
                        throw new InvalidOperationException(name + " failed to quarantine input");
                    if (!keptLayout())
                        throw new InvalidOperationException("Pending focus check hid the taskbar artwork");
                    // Another burst arrives while the first check is in flight.
                    data =
                        new InputFrame { pulses = 3, enter = true, deleting = true, commands = Chords.Erase };
                    app.Approve(top, child, false, .04, ref data);
                    guard.Finish(sent, result);
                    bool allowed = app.Approve(top, child, false, .05, ref data);
                    bool full = result == Verdict.Safe, pointer = full || result == Verdict.PointerOnly;
                    if (keptLayout() != pointer)
                        throw new InvalidOperationException(name + " incorrect taskbar visibility");
                    if (allowed != pointer || guard.Authorised != full || data.pulses != (full && !click ? 2 : 0) ||
                        data.primary != (pointer && click) || data.wheel != (pointer ? 120 : 0))
                        throw new InvalidOperationException(name + " unexpected delivery");
                    Console.WriteLine("UIA {0} = {1}, click {2}, delivered {3} pulses", name, result, click,
                                      data.pulses);
                    if (full)
                        return;
                    if (data.Keys || app.chargeDisplay.Busy || app.interactions.Busy || app.options.Started)
                        throw new InvalidOperationException(name + " retained text, light or sound");
                    app.PlayCue(top, .06, data, Accent.Copy);
                    if (app.options.Started)
                        throw new InvalidOperationException(name + " played audio");
                    data = new InputFrame();
                    app.Approve(top, child, false, .40, ref data);
                    if (guard.Checking)
                    {
                        guard.Finish(sent, Verdict.Safe);
                        app.Approve(top, child, false, .42, ref data);
                    }
                    if (data.Keys || app.chargeDisplay.Busy || app.options.Started)
                        throw new InvalidOperationException(name + " replayed a rejected batch");
                }
            }
            finally
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
        }
    }
}
