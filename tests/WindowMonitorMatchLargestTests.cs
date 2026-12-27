using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using NUnit.Framework;
using TileKeeper.Class;

namespace TileKeeper.Tests
{
    /// <summary>In-memory <see cref="IWin32Api"/> for exercising WindowMonitor without real windows.</summary>
    internal class MockWin32Api : IWin32Api
    {
        public List<(IntPtr Handle, int ProcessId)> TopLevelWindows = new List<(IntPtr, int)>();
        public int EnumerateTopLevelWindowsCount;
        public int GetProcessWindowHandlesCount;
        public Dictionary<IntPtr, RECT> Rects = new Dictionary<IntPtr, RECT>();
        public HashSet<IntPtr> Visible = new HashSet<IntPtr>();
        public List<IntPtr> SetWindowPosHandles = new List<IntPtr>();
        public uint WindowLong;
        public List<int> ShowWindowCommands = new List<int>();

        public string GetWindowClassName(IntPtr hWnd) => "";
        public bool IsWindowVisible(IntPtr hWnd) => Visible.Contains(hWnd);
        public bool IsIconic(IntPtr hWnd) => false;
        public IntPtr GetParent(IntPtr hWnd) => IntPtr.Zero;
        public void GetWindowRect(IntPtr hWnd, out RECT lpRect) =>
            lpRect = Rects.TryGetValue(hWnd, out RECT r) ? r : new RECT();
        public uint GetWindowLong(IntPtr hWnd, int nIndex) => WindowLong;
        public bool SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong) { WindowLong = dwNewLong; return true; }
        public bool ShowWindow(IntPtr hWnd, int nCmdShow)
        {
            ShowWindowCommands.Add(nCmdShow);
            if (nCmdShow == 9) WindowLong &= ~0x01000000u; // SW_RESTORE clears WS_MAXIMIZE
            return true;
        }
        public bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags)
        {
            SetWindowPosHandles.Add(hWnd);
            return true;
        }
        public bool MoveWindow(IntPtr hWnd, int x, int y, int w, int h, bool repaint) => true;
        public IntPtr GetTopWindow(IntPtr hWnd) => IntPtr.Zero;
        public string GetProcessCommandLine(int pid) => null;
        public bool SetForegroundWindow(IntPtr hWnd) => true;
        public bool RedrawWindow(IntPtr hWnd, uint flags) => true;
        public int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int valueSize) => 0;
        public bool IsWindow(IntPtr hWnd) => true;

        List<IntPtr> IWin32Api.GetProcessWindowHandles(int processId)
        {
            GetProcessWindowHandlesCount++;
            return new List<IntPtr>();
        }

        List<(IntPtr, int)> IWin32Api.EnumerateTopLevelWindows()
        {
            EnumerateTopLevelWindowsCount++;
            return new List<(IntPtr, int)>(TopLevelWindows);
        }
    }

    /// <summary>
    /// P1-5: MatchLargest window resolution must use ONE top-level enumeration per monitor
    /// tick, never a fresh EnumWindows per process.
    /// </summary>
    [TestFixture]
    public class WindowMonitorMatchLargestTests
    {
        [Test]
        public void BucketOverload_PicksLargestVisible_WithoutPerPidPass()
        {
            var mock = new MockWin32Api();
            var small = new IntPtr(1);
            var big = new IntPtr(2);
            foreach (var h in new[] { small, big })
                mock.Visible.Add(h);
            mock.Rects[small] = new RECT { Right = 100, Bottom = 100 }; // 10,000 px²
            mock.Rects[big]   = new RECT { Right = 300, Bottom = 200 }; // 60,000 px²

            var monitor = new WindowMonitor(mock);
            var bucket = new Dictionary<int, List<IntPtr>> { [42] = new List<IntPtr> { big, small } };

            IntPtr picked = monitor.ResolveLargestVisibleWindow(42, bucket);

            Assert.That(picked, Is.EqualTo(big));
            Assert.That(mock.GetProcessWindowHandlesCount, Is.EqualTo(0), "bucket must bypass the per-pid enumeration");
            Assert.That(mock.EnumerateTopLevelWindowsCount, Is.EqualTo(0));
        }

        [Test]
        public void ManageProgramScreenPosition_EnumeratesTopLevelWindows_OncePerTick()
        {
            var mock = new MockWin32Api();
            var win = new IntPtr(0xABC);
            int currentPid = Process.GetCurrentProcess().Id;
            mock.TopLevelWindows.Add((win, currentPid));
            mock.Visible.Add(win);
            mock.Rects[win] = new RECT { Right = 200, Bottom = 150 };

            var assignments = new[]
            {
                new ScreenAssignment(
                    new List<string> { Process.GetCurrentProcess().ProcessName },
                    true, 1, 1, new[] { -1 },
                    args: new List<string> { "" },
                    matchLargest: new List<bool> { true })
            };

            new WindowMonitor(mock).ManageProgramScreenPosition(assignments);

            Assert.That(mock.EnumerateTopLevelWindowsCount, Is.EqualTo(1), "exactly one EnumWindows pass per tick");
            Assert.That(mock.GetProcessWindowHandlesCount, Is.EqualTo(0), "no per-process EnumWindows pass");
            Assert.That(mock.SetWindowPosHandles, Does.Contain(win), "the bucket-resolved window still drives positioning");
        }

        // ── Process match resolution: args-matched row, not first same-name row ──

        private static ScreenAssignment Assign(List<string> programs, List<string> args, List<bool> matchLargest) =>
            new ScreenAssignment(programs, true, 1, programs.Count, new int[programs.Count],
                args: args, matchLargest: matchLargest);

        [Test]
        public void TryFindScreenMatch_SameExeTwice_SelectsArgsMatchedRow()
        {
            // Two shortcuts to the same exe on one screen. The second row opts into
            // MatchLargest; resolving the process must return that row so its flag is used.
            var assignments = new[]
            {
                Assign(new List<string> { "app", "app" },
                       new List<string> { "--one", "--two" },
                       new List<bool> { false, true })
            };

            bool found = WindowMonitor.TryFindScreenMatch(
                assignments, 1, "app", () => "\"C:\\apps\\app.exe\" --two",
                out int screen, out int index);

            Assert.That(found, Is.True);
            Assert.That(screen, Is.EqualTo(0));
            Assert.That(index, Is.EqualTo(1), "must select the args-matched row, not the first same-name row");
            Assert.That(assignments[0].MatchLargest[index], Is.True);
        }

        [Test]
        public void TryFindScreenMatch_ArgsMismatchOnFirstScreen_SearchesNextScreen()
        {
            var assignments = new[]
            {
                Assign(new List<string> { "app" }, new List<string> { "--one" }, new List<bool> { false }),
                Assign(new List<string> { "app" }, new List<string> { "--two" }, new List<bool> { true })
            };

            bool found = WindowMonitor.TryFindScreenMatch(
                assignments, 2, "app", () => "\"C:\\apps\\app.exe\" --two",
                out int screen, out int index);

            Assert.That(found, Is.True);
            Assert.That(screen, Is.EqualTo(1));
            Assert.That(index, Is.EqualTo(0));
        }

        [Test]
        public void TryFindScreenMatch_NullCommandLine_FallsBackToNameOnly()
        {
            var assignments = new[]
            {
                Assign(new List<string> { "app", "app" },
                       new List<string> { "--one", "--two" },
                       new List<bool> { false, true })
            };

            bool found = WindowMonitor.TryFindScreenMatch(
                assignments, 1, "app", () => null,
                out int screen, out int index);

            Assert.That(found, Is.True);
            Assert.That(screen, Is.EqualTo(0));
            Assert.That(index, Is.EqualTo(0), "WMI unavailable keeps the historic name-only first-row match");
        }

        [Test]
        public void TryFindScreenMatch_CommandLineFetchedAtMostOncePerProcess()
        {
            var assignments = new[]
            {
                Assign(new List<string> { "app", "app" },
                       new List<string> { "--one", "--two" },
                       new List<bool> { false, false }),
                Assign(new List<string> { "app" }, new List<string> { "--three" }, new List<bool> { false })
            };
            int calls = 0;

            WindowMonitor.TryFindScreenMatch(
                assignments, 2, "app", () => { calls++; return "\"C:\\apps\\app.exe\" --three"; },
                out int screen, out int index);

            Assert.That(calls, Is.EqualTo(1), "command line must be fetched lazily once for all rows/screens");
            Assert.That(screen, Is.EqualTo(1));
            Assert.That(index, Is.EqualTo(0));
        }

        [Test]
        public void TryFindScreenMatch_EmptyArgs_DoesNotFetchCommandLine()
        {
            var assignments = new[]
            {
                Assign(new List<string> { "app" }, new List<string> { "" }, new List<bool> { false })
            };
            int calls = 0;

            bool found = WindowMonitor.TryFindScreenMatch(
                assignments, 1, "app", () => { calls++; return "anything"; },
                out int screen, out int index);

            Assert.That(found, Is.True);
            Assert.That(calls, Is.EqualTo(0), "empty args short-circuit to name-only matching");
        }

        // ── Border mode: a maximized window must be restored, not resized while still maximized ──

        [Test]
        public void MoveWindowToArea_BorderMode_MaximizedWindow_RestoresBeforePlacing()
        {
            const uint WS_CAPTION = 0x00C00000;
            const uint WS_THICKFRAME = 0x00040000;
            const uint WS_MAXIMIZE = 0x01000000;
            const int SW_RESTORE = 9;
            var mock = new MockWin32Api { WindowLong = WS_CAPTION | WS_THICKFRAME | WS_MAXIMIZE };
            var monitor = new WindowMonitor(mock);
            var win = new IntPtr(0x321);

            monitor.MoveWindowToArea(win, new Rectangle(1920, 0, 1920, 1032), 960, 1032, 0, 0,
                                     borderless: false, bringToFront: false);

            Assert.That(mock.ShowWindowCommands, Does.Contain(SW_RESTORE),
                "a maximized window must leave the maximized state before SetWindowPos");
            Assert.That(mock.SetWindowPosHandles, Does.Contain(win));
            Assert.That(mock.WindowLong & WS_MAXIMIZE, Is.Zero, "the placed window must be in normal state");
        }
    }
}
