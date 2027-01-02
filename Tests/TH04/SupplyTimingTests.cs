using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using DxVBLibA;

// Exercises the compiled game in a disposable process without launching its menu or reading input.
internal sealed class SupplyTimingTests
{
    private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static;
    private readonly long frequency = Stopwatch.Frequency;
    private readonly Assembly assembly;
    private readonly Type gameType;
    private readonly object game;
    private readonly int[,] grid;
    private readonly int[,] terrain;

    private SupplyTimingTests(string executable, string sounds, IntPtr window)
    {
        assembly = Assembly.LoadFrom(executable);
        gameType = assembly.GetType("th.mainFRM", true);
        game = Activator.CreateInstance(gameType);
        assembly.GetType("th.THF", true).GetProperty("F", Members).SetValue(null, game, null);

        var audio = assembly.GetType("th.DXSound", true);
        var device = new DirectX8Class().DirectSoundCreate("");
        device.SetCooperativeLevel(window.ToInt32(), CONST_DSSCLFLAGS.DSSCL_PRIORITY);
        audio.GetField("objDS", Members).SetValue(null, device);
        audio.GetField("SoundPath", Members).SetValue(null, sounds);
        audio.GetField("string_0", Members).SetValue(null, Path.Combine(sounds, "narratives"));
        audio.GetField("NumPath", Members).SetValue(null, Path.Combine(sounds, "narratives", "nums"));
        Call("LoadAllSounds");

        foreach (var entry in new[] {
            "Treasure:6", "Key:8", "ControlPanel:9", "Mine:17", "MineGuard:19",
            "Laser:13", "Missile:14", "Reflector:20", "controler:29", "RBomb:11",
            "RMissile:15", "Wall:7", "ClosedDoor:24", "OpenDoor:25", "LockedDoor:26",
            "PassageMarker:23", "challenger:10", "Mouse:22", "JamesBrutus:28",
            "ChallWithKey:27", "Machine:21", "Water:12", "MineControl:18",
            "px:100", "py:150", "h:500", "V:-10000"
        })
        {
            var parts = entry.Split(':');
            Put(parts[0], int.Parse(parts[1]));
        }

        assembly.GetType("th.THConstVars", true).GetField("Difficulty", Members).SetValue(null, 1.0f);
        Put("Weapons", new[] { "gun", "sword", "bombs", "laser", "gmissile", "reflector", "control" });
        grid = (int[,])Read("Grid");
        terrain = (int[,])Read("BGrid");
    }

    [STAThread]
    private static void Main(string[] args)
    {
        if (args.Length < 2 || args.Length > 3)
            throw new ArgumentException("Usage: SupplyTimingTests.exe <game exe> <sounds directory> [--live|--collection|--occupancy|--defects|--save|--mind|--mind-live|--mind-save|--water-live|--water|--water-mechanics|--water-save|--water-new|--water-dialog|--water-overlay|--water-overlay-save|--minefield]");

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        using (var window = new Form())
        {
            var test = new SupplyTimingTests(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), window.Handle);
            switch (args.Length == 3 ? args[2] : "")
            {
                case "--minefield": test.Minefield(); break;
                case "--live": test.LiveTimer(); break;
                case "--collection": test.Collection(); break;
                case "--occupancy": test.Occupancy(); break;
                case "--defects": test.Collection(); test.Occupancy(); test.LegacySupplyStates(); break;
                case "--save": test.SaveRoundTrip(); break;
                case "--mind": test.MindControlTiming(); break;
                case "--mind-live": test.LiveMindControl(); break;
                case "--mind-save": test.MindControlSaveRoundTrip(); break;
                case "--water-live": test.LiveWaterTiming(); break;
                case "--water": test.WaterClockTests(); break;
                case "--water-mechanics": test.WaterMechanics(); break;
                case "--water-save": test.WaterSaveRoundTrip(); break;
                case "--water-new": test.WaterNewGame(); break;
                case "--water-dialog": test.WaterLoadDialogs(); break;
                case "--water-overlay": test.WaterOverlayTests(); break;
                case "--water-overlay-save": test.WaterOverlayRoundTrip(); break;
                case "": test.Accelerated(); break;
                default: throw new ArgumentException("Unknown test mode.");
            }
        }
    }

    private void Minefield()
    {
        foreach (int occupants in new[] { 1, 0, 2, -1 })
        {
            var roster = NewRoster();
            Put("MineX", 140); Put("MineY", 70); Put("BlewUpMineControl", false);
            Put("px", 140); Put("py", 100); Put("short_1", 16);
            Put("GX", 140); Put("GY", 79); Put("GFront", 180); Put("GSpeed", 0);
            Put("IsDoingGMissile", true);
            for (int y = 71; y <= 79; ++y) grid[140,y] = terrain[140,y] = 17;
            grid[140,79] = 16;
            grid[140,70] = terrain[140,70] = 18;
            grid[5,70] = terrain[5,70] = 19;
            grid[90,90] = terrain[90,90] = 9;
            for (int i = 0; i < occupants; ++i)
                Call("RefreshOpponent", Guard(roster, i + 2, 140, 70), true);
            if (occupants == -1) grid[140,70] = 16; // Temporary missile marker.
            Check(grid[140,70] == (occupants > 0 ? 10 : occupants == 0 ? 18 : 16)
                && terrain[140,70] == 18, "Centre fixture");
            for (int step = 1; step <= 8; ++step)
            {
                Call("RemoteControlMissile");
                Check((bool)Read("IsDoingGMissile") && !(bool)Read("BlewUpMineControl")
                    && (int)Read("GY") == 79 - step, "Premature destruction");
            }
            Call("RemoteControlMissile");
            Check(!(bool)Read("IsDoingGMissile") && (bool)Read("BlewUpMineControl")
                && grid[140,70] == 12 && terrain[140,70] == 12
                && grid[140,79] == 12 && terrain[140,79] == 12
                && grid[5,70] == 12 && terrain[5,70] == 12
                && grid[90,90] == 9 && terrain[90,90] == 9, "Flood, fixture " + occupants);

            // Even a stale centre and fresh missile must not restart the sequence.
            grid[140,70] = terrain[140,70] = 18;
            grid[5,70] = terrain[5,70] = 19;
            Put("GY", 71); Put("IsDoingGMissile", true);
            Call("RemoteControlMissile");
            Check((bool)Read("IsDoingGMissile") && terrain[140,70] == 18 &&
                terrain[5,70] == 19, "Repeated destruction");
            Console.WriteLine("PASS centre " + (occupants < 0 ? "overlay" : "guards=" + occupants));
        }
    }

    private bool BufferPlaying(string name)
    {
        return (((DirectSoundSecondaryBuffer8)Read(name)).GetStatus() & CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) != 0;
    }

    private void WaterOverlayTests()
    {
        var difficulty = assembly.GetType("th.THConstVars", true).GetField("Difficulty", Members);
        var swimDirection = gameType.GetNestedType("SwimDirection", Members);
        var walkDirection = gameType.GetMethod("MovePlayer", Members).GetParameters()[0].ParameterType;
        foreach (float level in new[] { 1f, 2f, 3f, 4f })
        {
            difficulty.SetValue(null, level);
            StartWaterFixture();
            Call("ResetWaterTiming");
            Put("WDepth", 15); Put("WH", 678); Put("h", 468); Put("DidNotSwim", 3);
            grid[99,150] = terrain[99,150] = 12;
            grid[100,149] = terrain[100,149] = 12;
            grid[100,151] = terrain[100,151] = 12;
            grid[101,150] = terrain[101,150] = 7;
            WaterTick(0);
            WaterTick(frequency / 4);
            long progress = WaterProgress;
            var guard = Guard((Array)Read("challs"), 2, 90, 150);
            Call("MoveReinforcement", guard);
            guard.GetType().GetMethod("AdvanceActivation", Members).Invoke(guard, null);
            Check(grid[100,150] == 10 && terrain[100,150] == 12, "Actual reinforcement fallback on water.");
            Call("Determine");
            Check((bool)Read("IsInWater") && (int)Read("h") == 468 && (int)Read("WDepth") == 15 &&
                !(bool)Read("IsResting") && (int)Read("DidNotSwim") == 3 && WaterProgress == progress &&
                Read("waterLastTimestamp") != null && BufferPlaying("WaterSound"), "Occupied water remains submerged.");
            var audient = new object[] { 100, 150, 0 };
            Check((int)Call("AudientTile", audient) == 10 && (int)audient[2] == 12, "Opponent and water terrain remain available to Audient.");
            Check(ReferenceEquals(guard, Call("FindNeedleTarget", 100, 150)), "Opponent remains a valid target.");
            Call("TargetBeep");
            Check(BufferPlaying("TargetSound"), "Target cue remains audible.");
            Put("movedInLastTick", false);
            Call("swim", Enum.Parse(swimDirection, "east"));
            Check((int)Read("px") == 100 && (bool)Read("IsInWater") && (int)Read("h") == 468 &&
                (int)Read("WDepth") == 15 && (int)Read("DidNotSwim") == 0 && WaterProgress == progress,
                "Blocked swimming preserves water state and existing movement idle reset.");
            Call("swim", Enum.Parse(swimDirection, "west"));
            Check((int)Read("px") == 99 && (bool)Read("IsInWater") && (int)Read("h") == 468 &&
                (int)Read("WDepth") == 15 && WaterProgress == progress, "Swimming off occupied square stays submerged.");
            Call("RestoreOpponentTile", guard);
            guard.GetType().GetField("x", Members).SetValue(guard, 90);
            Call("RefreshOpponent", guard, true);
            Check(grid[100,150] == 12 && terrain[100,150] == 12, "Moving opponent reveals water.");

            StartWaterFixture();
            Call("ResetWaterTiming");
            Put("DidNotSwim", 0);
            Put("short_1", 16); Put("short_2", 2); Put("UnlimitedBullets", false);
            grid[100,151] = terrain[100,151] = 12;
            grid[100,152] = terrain[100,152] = 12;
            grid[101,151] = terrain[101,151] = 0;
            Call("DepthDecrease");
            Call("FireRemoteControlMissile");
            Put("GSpeed", 0);
            Call("RemoteControlMissile");
            Check((bool)Read("IsDoingGMissile") && (int)Read("short_2") == 1 &&
                grid[100,151] == 16 && terrain[100,151] == 12, "Active missile overlays water.");
            Put("movedInLastTick", false);
            Call("swim", Enum.Parse(swimDirection, "down"));
            Put("h", 468); Put("WH", 678);
            WaterTick(0); WaterTick(frequency / 4);
            progress = WaterProgress;
            Call("swim", Enum.Parse(swimDirection, "north"));
            Check((int)Read("py") == 151 && (bool)Read("IsInWater") && (int)Read("WDepth") == 1 &&
                (int)Read("h") == 468 && grid[100,151] == 16 && terrain[100,151] == 12 &&
                WaterProgress == progress && BufferPlaying("WaterSound"), "Swimming onto active missile overlay preserves water.");
            Put("DidNotSwim", 2);
            Call("Determine");
            Check((int)Read("DidNotSwim") == 2 && (int)Read("h") == 468 &&
                terrain[100,151] == 12 && WaterProgress == progress, "Repeated arrival preserves underlying water and progress.");
            Call("RemoteControlMissile");
            Check(grid[100,151] == 12 && terrain[100,151] == 12 && grid[100,152] == 16,
                "Moving missile restores water.");
            Call("GExplodeMissile", false);
            Check(!(bool)Read("IsDoingGMissile") && grid[100,152] == 12 && terrain[100,152] == 12,
                "Detonation restores water.");
            Call("swim", Enum.Parse(swimDirection, "east"));
            Check((int)Read("px") == 101 && !(bool)Read("IsInWater") && (int)Read("h") == 678 &&
                (int)Read("WDepth") == 0 && BufferPlaying("BreathSound") && !BufferPlaying("WaterSound"),
                "Genuine dry-land exit retains health restoration and audio.");

            // Walking from dry land into water covered by a living opponent is a real entry.
            var entryGuard = Guard((Array)Read("challs"), 3, 100, 151);
            Put("h", 470);
            Put("movedInLastTick", false);
            Call("MovePlayer", Enum.Parse(walkDirection, "west", true));
            Check((int)Read("px") == 100 && (bool)Read("IsInWater") && (int)Read("WDepth") == 1 &&
                (int)Read("WH") == 470 && (int)Read("h") == 470 && grid[100,151] == 10 &&
                terrain[100,151] == 12 && BufferPlaying("WaterSound") &&
                ReferenceEquals(entryGuard, Call("FindNeedleTarget", 100,151)), "Genuine entry through living guard overlay.");
            Console.WriteLine("PASS water overlays difficulty {0}: guard fallback, blocked/valid movement, targeting, missile movement/detonation, genuine exit and entry.", level);
        }
    }

    private void StartWaterFixture()
    {
        Call("BuildWalls");
        NewRoster();
        Put("px", 100);
        Put("py", 150);
        Put("h", 500);
        grid[100, 150] = terrain[100, 150] = 12;
        Put("IsInWater", false);
        Call("Determine");
        Check((bool)Read("IsInWater") && (int)Read("WDepth") == 1 &&
            (int)Read("WH") == 500 && !(bool)Read("IsResting"), "Water entry.");
    }

    private void LiveWaterTiming()
    {
        StartWaterFixture();
        var timer = (Timer)gameType.GetProperty("Timer1", Members).GetValue(game, null);
        var watch = Stopwatch.StartNew();
        int callbacks = 0, previousCallbacks = 0, checkpoints = 0, previousHealth = 500;
        double previous = 0;
        var intervals = new System.Collections.Generic.List<double>();
        timer.Tick += delegate
        {
            callbacks++;
            int health = (int)Read("h");
            if (health != previousHealth)
            {
                double now = watch.Elapsed.TotalMilliseconds;
                int phase = checkpoints / 5;
                int expected = phase == 0 ? -10 : phase == 1 ? -20 : 3;
                Check(health - previousHealth == expected, "Native checkpoint health delta.");
                if (checkpoints != 0) intervals.Add(now - previous);
                Console.WriteLine("Checkpoint {0}: {1:F3} ms, {2} callbacks, HP delta {3}, depth {4}",
                    checkpoints + 1, now - previous, callbacks - previousCallbacks, expected, Read("WDepth"));
                previous = now;
                previousCallbacks = callbacks;
                previousHealth = health;
                checkpoints++;
                if (checkpoints == 5) Put("WDepth", 10);
                if (checkpoints == 10)
                {
                    Put("WDepth", 1);
                    Call("DepthDecrease");
                    Check((bool)Read("IsResting"), "Surface transition.");
                }
                if (checkpoints == 15)
                {
                    timer.Stop();
                    Application.ExitThread();
                }
            }
            if (watch.Elapsed.TotalSeconds > 45) throw new TimeoutException("Water checkpoints exceeded test deadline.");
        };
        timer.Start();
        Application.Run();
        Check(checkpoints == 15, "All native water checkpoints.");
        double sum = 0, min = double.MaxValue, max = 0;
        foreach (double interval in intervals)
        {
            sum += interval;
            min = Math.Min(min, interval);
            max = Math.Max(max, interval);
        }
        Console.WriteLine("Native water mean {0:F3} ms, range {1:F3}-{2:F3} ms, {3} intervals after first checkpoint.", sum / intervals.Count, min, max, intervals.Count);
    }

    private long WaterInterval { get { return frequency * 1600 / 1000; } }
    private long WaterProgress { get { return (long)Read("waterElapsedTicks"); } }
    private void WaterTick(long timestamp) { Call("DoIfInWater", timestamp); }

    private void WaterClockTests()
    {
        StartWaterFixture();
        var globals = assembly.GetType("th.THConstVars", true);
        var keyLock = globals.GetField("CannotDoKeydown", Members);
        WaterTick(0);
        for (long t = frequency / 8; t < WaterInterval - 1; t += frequency / 8) WaterTick(t);
        WaterTick(WaterInterval - 1);
        Check((int)Read("h") == 500 && (int)Read("DidNotSwim") == 0, "One tick before first checkpoint.");
        WaterTick(WaterInterval);
        Check((int)Read("h") == 490 && (int)Read("DidNotSwim") == 1 && WaterProgress == 0, "Exact first checkpoint.");
        WaterTick(WaterInterval + frequency * 7 / 1000);
        WaterTick(WaterInterval + frequency * 19 / 1000);
        long jitter = WaterProgress;
        Check(jitter == frequency * 19 / 1000, "Fractional jitter.");
        WaterTick(WaterInterval + frequency * 269 / 1000);
        long after250 = WaterProgress;
        Check(after250 == jitter + frequency / 4, "250 ms accepted.");
        WaterTick(WaterInterval + frequency * 520 / 1000);
        WaterTick(100 * frequency);
        Check(WaterProgress == after250 && (int)Read("h") == 490, "Stalls excluded with no catch-up.");
        Call("disableGameLoop");
        WaterTick(200 * frequency);
        Check(WaterProgress == after250, "Menu and dialog suspension.");
        // The old water counter retained its partial interval across dry land.
        Put("IsInWater", false);
        WaterTick(201 * frequency);
        Put("IsInWater", true);
        WaterTick(300 * frequency);
        Check(WaterProgress == after250, "Land time excluded; partial checkpoint retained.");
        Call("SuspendElapsedTiming");
        Call("updateFrame");
        Check(Read("waterLastTimestamp") != null, "Eligible outer frame samples clock.");
        long anchor = (long)Read("waterLastTimestamp");
        long prior = WaterProgress;
        Put("gameplayFrameActive", true);
        Call("updateFrame");
        Check((long)Read("waterLastTimestamp") == anchor && WaterProgress == prior, "Nested frame excluded.");
        var timer = (Timer)gameType.GetProperty("Timer1", Members).GetValue(game, null);
        int nested = 0;
        EventHandler observer = delegate
        {
            nested++;
            Check(WaterProgress == prior && (long)Read("waterLastTimestamp") == anchor, "Audio-pumped nested frame excluded.");
        };
        timer.Tick += observer;
        timer.Start();
        try
        {
            assembly.GetType("th.DXSound", true).GetMethod("PlaySound", Members).Invoke(null,
                new object[] { Read("RadioSound"), true, false, false, 0, 0, "", true });
        }
        finally { timer.Stop(); timer.Tick -= observer; Put("gameplayFrameActive", false); }
        Check(nested > 0, "Native nested callback delivery.");
        keyLock.SetValue(null, true);
        Call("updateFrame");
        Check(Read("waterLastTimestamp") == null && WaterProgress == prior, "Input lock suspends clock.");
        Put("IsLaunchingNeedle", true);
        Put("needleTracker", 0);
        Call("updateFrame");
        Check(Read("waterLastTimestamp") != null, "Needle exception.");
        Put("IsLaunchingNeedle", false);
        Put("IsLaunchingControl", true);
        Put("controlLaunchTracker", 0);
        Call("updateFrame");
        Check(Read("waterLastTimestamp") != null, "MCB projectile exception.");
        Put("IsLaunchingControl", false);
        keyLock.SetValue(null, false);
        Call("pauseOrUnpauseGame");
        Call("updateFrame");
        Check(Read("waterLastTimestamp") == null && (bool)Read("IsInPauseState"), "Explicit pause.");
        Call("pauseOrUnpauseGame");
        Check(Read("waterLastTimestamp") == null && !(bool)Read("IsInPauseState"), "Resume fresh anchor.");
        Console.WriteLine("PASS exact water threshold, jitter, stalls, dry-land phase, pause, menu, projectile eligibility and {0} native nested callbacks.", nested);
    }

    private void WaterMechanics()
    {
        bool corrected = gameType.GetMethod("DoIfInWater", Members).GetParameters().Length == 1;
        long stamp = 0;
        Action checkpoint = delegate
        {
            if (corrected)
            {
                long end = stamp + WaterInterval;
                while (stamp < end)
                {
                    stamp = Math.Min(end, stamp + frequency / 5);
                    WaterTick(stamp);
                }
            }
            else for (int i = 0; i < 101; i++) Call("DoIfInWater");
        };
        var globals = assembly.GetType("th.THConstVars", true);
        var difficulty = globals.GetField("Difficulty", Members);
        foreach (float level in new[] { 1f, 2f, 3f, 4f })
        {
            difficulty.SetValue(null, level);
            StartWaterFixture();
            Put("DidNotSwim", 0);
            Put("UnlimitedHealth", false);
            if (corrected) { Call("ResetWaterTiming"); WaterTick(stamp); }
            else Put("waterTracker", 0);
            checkpoint();
            Check((int)Read("h") == 490 && (int)Read("WDepth") == 1, "Shallow health and first idle checkpoint.");
            checkpoint();
            Check((int)Read("h") == 480 && (int)Read("WDepth") == 2, "Second idle checkpoint sinks.");
            Put("WDepth", 9);
            checkpoint();
            Check((int)Read("h") == 460 && (int)Read("WDepth") == 10, "Sinking before deep health calculation.");
            Put("WDepth", 30);
            checkpoint();
            Check((int)Read("h") == 440 && (int)Read("WDepth") == 30, "Maximum depth.");
            Put("UnlimitedHealth", true);
            checkpoint();
            Check((int)Read("h") == 440 && (int)Read("DidNotSwim") >= 2, "Unlimited health preserves sinking.");
            Put("UnlimitedHealth", false);
            // An already alerted adjacent guard uses the same attack path on land and in water.
            var hostile = Guard((Array)Read("challs"), 2, 99, 150);
            hostile.GetType().GetField("IsFighting", Members).SetValue(hostile, true);
            hostile.GetType().GetField("IsDoingBomb", Members).SetValue(hostile, true);
            var scan = hostile.GetType().GetMethod("ScanForChar", Members);
            var attack = hostile.GetType().GetMethod("FinishAttack", Members);
            Check(!(bool)scan.Invoke(hostile, new object[] { 1 }), "Deep water hides player.");
            Put("WDepth", 1);
            Check((bool)scan.Invoke(hostile, new object[] { 1 }), "Shallow player detected.");
            attack.Invoke(hostile, null);
            Check((int)Read("h") < 440, "Hostile attack damages shallow player.");
            Put("h", 440);
            Put("WDepth", 30);
            var direction = gameType.GetNestedType("SwimDirection", Members);
            grid[101, 150] = terrain[101, 150] = 12;
            Put("movedInLastTick", false);
            Call("swim", Enum.Parse(direction, "east"));
            Check((int)Read("px") == 101 && (int)Read("DidNotSwim") == 0, "Horizontal movement resets idle counter.");
            Put("movedInLastTick", true);
            Call("swim", Enum.Parse(direction, "east"));
            Check((int)Read("px") == 101, "Held swimming waits for recording.");
            Put("movedInLastTick", false);
            grid[102, 150] = terrain[102, 150] = 7;
            Call("swim", Enum.Parse(direction, "east"));
            Check((int)Read("px") == 101 && (int)Read("DidNotSwim") == 0, "Blocked movement resets idle counter.");
            Put("WDepth", 1);
            Call("swim", Enum.Parse(direction, "up"));
            Check((bool)Read("IsResting") && (int)Read("WDepth") == 0, "Surface and breath cue.");
            Put("px", 100);
            Check((bool)scan.Invoke(hostile, new object[] { 1 }), "Resting player detected.");
            attack.Invoke(hostile, null);
            Check((int)Read("h") < 440, "Hostile attack damages resting player.");
            Put("px", 101);
            Put("h", 499);
            checkpoint();
            Check((int)Read("h") == 502, "Recovery overshoot retained.");
            checkpoint();
            Check((int)Read("h") == 502, "No recovery above entry health.");
            Put("h", 30);
            Put("WarnedOfHealth", false);
            Call("CharDied", false);
            Check((bool)Read("WarnedOfHealth") && Path.GetFileName((string)globals.GetField("string_0", Members).GetValue(null)) == "r16.wav", "Low-health TSS cue.");
            Call("CharDied", false);
            Put("h", 31);
            Call("CharDied", false);
            Check(!(bool)Read("WarnedOfHealth"), "Warning rearms.");
            Call("swim", Enum.Parse(direction, "down"));
            Check(!(bool)Read("IsResting") && (int)Read("WDepth") == 1, "Dive again.");
            grid[102, 150] = terrain[102, 150] = 0;
            Call("swim", Enum.Parse(direction, "east"));
            Check(!(bool)Read("IsInWater") && (int)Read("h") == 500, "Water exit restores entry health.");
            StartWaterFixture();
            Put("DidNotSwim", 0);
            if (corrected) { Call("ResetWaterTiming"); WaterTick(stamp); }
            else Put("waterTracker", 0);
            grid[101, 150] = terrain[101, 150] = 12;
            foreach (int depth in new[] { 1, 10 })
            {
                Put("WDepth", depth);
                int startHealth = (int)Read("h");
                for (int step = 0; step < 4; step++)
                {
                    Put("movedInLastTick", false);
                    Call("swim", Enum.Parse(direction, step % 2 == 0 ? "east" : "west"));
                    checkpoint();
                    Check((int)Read("WDepth") == depth && (int)Read("h") == startHealth - (step + 1) * (depth < 10 ? 10 : 20),
                        "Continuous swimming preserves depth and depletion.");
                }
            }
            Console.WriteLine("PASS water mechanics difficulty {0}: shallow/deep health, sinking, cap, cheat, swim pacing, movement, rest, overshoot, warning and exit.", level);
        }
    }

    private void WaterOverlayRoundTrip()
    {
        string input = Environment.GetEnvironmentVariable("TH_SUPPLY_LEGACY_FIXTURE");
        if (string.IsNullOrEmpty(input)) throw new InvalidOperationException("Missing disposable save fixture.");
        Put("stuff", "nnothing.wav|nsnake.wav|nsword.wav|ncartrige.wav|nhealth.wav|nportal.wav|nvault.wav|nwall.wav|nchest.wav|npanel1.wav|nguard.wav|nbomb.wav|nwater.wav|nlaser.wav|nmissile.wav|nrmissile.wav|nglmissile.wav|nmine.wav|ncmine.wav|ngmine.wav|nreflector.wav|nmachine.wav|nmouse.wav|nnothing.wav|ncdoor.wav|nodoor.wav|ncldoor.wav|ngkey.wav|nbrutus.wav|ncontrol.wav".Split('|'));
        var saved = Call("ReadSavedGame", input);
        var type = saved.GetType();
        Action<string, object> set = (name, value) => type.GetField(name, Members).SetValue(saved, value);
        var underlying = (int[,])type.GetField("Terrain", Members).GetValue(saved);
        var visible = (int[,])type.GetField("VisibleGrid", Members).GetValue(saved);
        underlying[100,150] = 12; visible[100,150] = 16;
        set("px", 100); set("py", 150); set("WH", 678); set("h", 468);
        set("UnlimitedHealth", false); set("IsFightingLast", false);
        set("IsInWater", true); set("WDepth", 15);
        set("IsDoingGMissile", true); set("GX", 100); set("GY", 150); set("GSpeed", 0); set("GFront", 0);
        Put("short_1", 16);
        Call("ValidateSavedGame", saved); Call("PrepareSavedGame", saved); Call("InstallSavedGame", saved);
        Call("UnmuteSounds"); Call("Determine");
        Check((bool)Read("IsInWater") && (int)Read("WDepth") == 15 && (int)Read("h") == 468 &&
            ((int[,])Read("BGrid"))[100,150] == 12, "Loaded water with missile overlay.");
        string output = input + ".overlay-roundtrip";
        try
        {
            var serializer = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), game, gameType.GetMethod("SerializeSave", Members));
            Call("WriteSaveTransaction", output, serializer);
            var loaded = Call("ReadSavedGame", output);
            Call("ValidateSavedGame", loaded); Call("PrepareSavedGame", loaded); Call("InstallSavedGame", loaded);
            Call("Determine");
            Check((bool)Read("IsDoingGMissile") && (bool)Read("IsInWater") && (int)Read("h") == 468 &&
                (int)Read("WDepth") == 15 && ((int[,])Read("BGrid"))[100,150] == 12 && WaterProgress == 0,
                "Actual overlay save/reload preserves underlying water, health and fresh clock.");
        }
        finally { if (File.Exists(output)) File.Delete(output); }
        Console.WriteLine("PASS legacy-format active missile water overlay save and reload.");
    }

    private void WaterSaveRoundTrip()
    {
        string input = Environment.GetEnvironmentVariable("TH_SUPPLY_LEGACY_FIXTURE");
        if (string.IsNullOrEmpty(input)) throw new InvalidOperationException("Missing disposable save fixture.");
        Put("stuff", "nnothing.wav|nsnake.wav|nsword.wav|ncartrige.wav|nhealth.wav|nportal.wav|nvault.wav|nwall.wav|nchest.wav|npanel1.wav|nguard.wav|nbomb.wav|nwater.wav|nlaser.wav|nmissile.wav|nrmissile.wav|nglmissile.wav|nmine.wav|ncmine.wav|ngmine.wav|nreflector.wav|nmachine.wav|nmouse.wav|nnothing.wav|ncdoor.wav|nodoor.wav|ncldoor.wav|ngkey.wav|nbrutus.wav|ncontrol.wav".Split('|'));
        StartWaterFixture();
        Put("DidNotSwim", 1);
        WaterTick(0);
        WaterTick(frequency / 4);
        long prior = WaterProgress;
        int priorDepth = (int)Read("WDepth");
        int priorHealth = (int)Read("h");
        int priorIdle = (int)Read("DidNotSwim");
        Call("disableGameLoop");
        try
        {
            Call("ReadSavedGame", input + ".missing");
            throw new InvalidOperationException("Missing save unexpectedly loaded.");
        }
        catch (TargetInvocationException ex)
        {
            if (!(ex.InnerException is FileNotFoundException)) throw;
        }
        WaterTick(10 * frequency);
        Check(WaterProgress == prior && (int)Read("h") == priorHealth &&
            (int)Read("WDepth") == priorDepth && (int)Read("DidNotSwim") == priorIdle &&
            (bool)Read("IsInWater") && !(bool)Read("IsResting"), "Failed staged load retains water state.");
        foreach (float difficulty in new[] { 1f, 2f, 3f, 4f })
        foreach (int depth in new[] { -1, 0, 1, 10, 30 })
        foreach (int precedingDepth in new[] { -1, 0, 15 })
        {
            var saved = Call("ReadSavedGame", input);
            var type = saved.GetType();
            Action<string, object> set = (name, value) => type.GetField(name, Members).SetValue(saved, value);
            var underlying = (int[,])type.GetField("Terrain", Members).GetValue(saved);
            var visible = (int[,])type.GetField("VisibleGrid", Members).GetValue(saved);
            bool inWater = depth >= 0;
            int savedDepth = Math.Max(0, depth);
            underlying[100, 150] = visible[100, 150] = inWater ? 12 : 0;
            set("px", 100); set("py", 150);
            set("WH", 500); set("h", 400);
            set("UnlimitedHealth", false);
            set("IsFightingLast", false);
            set("Difficulty", difficulty);
            set("IsInWater", inWater); set("WDepth", savedDepth);
            Put("IsInWater", precedingDepth >= 0);
            Put("WDepth", Math.Max(0, precedingDepth));
            Put("IsResting", precedingDepth == 0);
            Put("DidNotSwim", 7);
            Put("h", 123);
            Put("WH", 321);
            Call("ValidateSavedGame", saved);
            Call("PrepareSavedGame", saved);
            Call("InstallSavedGame", saved);
            Check((bool)Read("IsInWater") == inWater && (int)Read("WDepth") == savedDepth && (int)Read("WH") == 500 &&
                WaterProgress == 0 && Read("waterLastTimestamp") == null, "Legacy water fields and fresh clock.");
            Check((bool)Read("IsResting") == (depth == 0) && (int)Read("DidNotSwim") == 0,
                "Reconstructed resting and idle state regardless of prior session.");
            Call("UnmuteSounds");
            Call("Determine");
            var water = (DirectSoundSecondaryBuffer8)Read("WaterSound");
            bool waterPlaying = (water.GetStatus() & CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) != 0;
            Check(waterPlaying == (depth > 0), "Restored water loop follows saved depth.");
            string output = input + ".water-roundtrip";
            var serializer = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), game, gameType.GetMethod("SerializeSave", Members));
            try
            {
                Call("WriteSaveTransaction", output, serializer);
                var loaded = Call("ReadSavedGame", output);
                Call("ValidateSavedGame", loaded);
                Call("PrepareSavedGame", loaded);
                Call("InstallSavedGame", loaded);
                Check((bool)Read("IsInWater") == inWater && (int)Read("WDepth") == savedDepth && (int)Read("h") == 400 &&
                    WaterProgress == 0 && (bool)Read("IsResting") == (depth == 0) && (int)Read("DidNotSwim") == 0,
                    "Actual save and reload.");
            }
            finally { if (File.Exists(output)) File.Delete(output); }
            WaterTick(0);
            for (long t = frequency / 5; t < WaterInterval; t += frequency / 5) WaterTick(t);
            Check((int)Read("h") == 400, "No premature loaded checkpoint.");
            WaterTick(WaterInterval);
            Check((int)Read("h") == (depth < 0 ? 400 : depth == 0 ? 403 : depth < 10 ? 390 : 380) &&
                (int)Read("WDepth") == savedDepth, "Loaded checkpoint preserves depth until the second idle checkpoint.");
            if (depth == 1)
            {
                Call("DepthDecrease");
                var breath = (DirectSoundSecondaryBuffer8)Read("BreathSound");
                Check((bool)Read("IsResting") && (int)Read("WDepth") == 0 &&
                    (breath.GetStatus() & CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) != 0 &&
                    (water.GetStatus() & CONST_DSBSTATUSFLAGS.DSBSTATUS_PLAYING) == 0, "Surface after loaded dive plays breath and stops water.");
            }
        }
        Console.WriteLine("PASS 60 legacy/new round trips (land and four depths, three preceding states, four difficulties), native water audio and failed staged load.");
    }

    private void WaterNewGame()
    {
        StartWaterFixture();
        Put("h", 10);
        WaterTick(0);
        for (long t = frequency / 5; t < WaterInterval; t += frequency / 5) WaterTick(t);
        WaterTick(WaterInterval);
        Check((int)Read("h") == 0 && (int)Read("DidNotSwim") == 1, "Drowning leaves transient idle count.");
        // The menu is deliberately excluded; call the actual new-game construction routine.
        var audio = assembly.GetType("th.DXSound", true);
        string narratives = (string)audio.GetField("string_0", Members).GetValue(null);
        Put("directSoundSecondaryBuffer8_0", audio.GetMethod("LoadSound", Members).Invoke(null, new object[] { Path.Combine(narratives, "nloading.wav") }));
        Call("InitGame");
        Check((int)Read("h") == 500 && !(bool)Read("IsInWater") && !(bool)Read("IsResting") &&
            (int)Read("WDepth") == 0 && (int)Read("DidNotSwim") == 0 && WaterProgress == 0, "New game after drowning starts dry.");
        Put("IsResting", true);
        Put("DidNotSwim", 7);
        Call("InitVars");
        Check(!(bool)Read("IsResting") && (int)Read("DidNotSwim") == 0, "New-game initialization clears previous surface state.");
        Console.WriteLine("PASS actual new-game construction after drowning and explicit stale surface state reset.");
    }

    private delegate bool WindowVisitor(IntPtr window, IntPtr data);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern bool EnumThreadWindows(uint threadId, WindowVisitor visitor, IntPtr data);
    [DllImport("user32.dll")] private static extern bool EnumChildWindows(IntPtr window, WindowVisitor visitor, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr window, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr window, StringBuilder name, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr wParam, string lParam);
    [DllImport("user32.dll")] private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    private void WaterLoadDialogs()
    {
        StartWaterFixture();
        Put("IsFull", true);
        Put("WDepth", 15);
        Put("h", 468);
        Put("DidNotSwim", 4);
        WaterTick(0);
        WaterTick(frequency / 4);
        long progress = WaterProgress;
        var gameTimer = (Timer)gameType.GetProperty("Timer1", Members).GetValue(game, null);
        uint thread = GetCurrentThreadId();
        foreach (bool invalidSlot in new[] { false, true })
        {
            bool promptHandled = false, errorHandled = false;
            var elapsed = Stopwatch.StartNew();
            using (var dialogPoll = new Timer { Interval = 50 })
            {
                dialogPoll.Tick += delegate
                {
                    if (elapsed.Elapsed.TotalSeconds > 10) throw new TimeoutException("Load dialog was not handled.");
                    EnumThreadWindows(thread, delegate(IntPtr window, IntPtr unused)
                    {
                        var title = new StringBuilder(128);
                        GetWindowText(window, title, title.Capacity);
                        if (title.ToString() != "Load Game") return true;
                        var name = new StringBuilder(128);
                        GetClassName(window, name, name.Capacity);
                        if (name.ToString() == "#32770" && promptHandled)
                        {
                            errorHandled = true;
                            PostMessage(window, 0x10, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
                            return false;
                        }
                        if (promptHandled) return true;
                        if (!invalidSlot)
                        {
                            promptHandled = true;
                            PostMessage(window, 0x10, IntPtr.Zero, IntPtr.Zero); // WM_CLOSE
                            return false;
                        }
                        IntPtr edit = IntPtr.Zero, ok = IntPtr.Zero;
                        EnumChildWindows(window, delegate(IntPtr child, IntPtr ignored)
                        {
                            name.Clear(); title.Clear();
                            GetClassName(child, name, name.Capacity);
                            GetWindowText(child, title, title.Capacity);
                            if (name.ToString().IndexOf("EDIT", StringComparison.OrdinalIgnoreCase) >= 0) edit = child;
                            if (title.ToString().Replace("&", "") == "OK") ok = child;
                            return true;
                        }, IntPtr.Zero);
                        if (edit == IntPtr.Zero || ok == IntPtr.Zero) return true;
                        SendMessage(edit, 0xC, IntPtr.Zero, "0"); // WM_SETTEXT
                        promptHandled = true;
                        PostMessage(ok, 0xF5, IntPtr.Zero, IntPtr.Zero); // BM_CLICK
                        return false;
                    }, IntPtr.Zero);
                };
                gameTimer.Start();
                dialogPoll.Start();
                try { Check(!(bool)Call("file_load_click"), "Cancelled or invalid slot must return false."); }
                finally { dialogPoll.Stop(); }
            }
            Check(promptHandled && (!invalidSlot || errorHandled) && gameTimer.Enabled, "Native prompt completed and timer restored.");
            gameTimer.Stop();
            Check((bool)Read("IsInWater") && !(bool)Read("IsResting") && (int)Read("WDepth") == 15 &&
                (int)Read("h") == 468 && (int)Read("WH") == 500 && (int)Read("DidNotSwim") == 4 &&
                WaterProgress == progress && Read("waterLastTimestamp") == null, "Complete active water state retained.");
            WaterTick(100 * frequency);
            Check(WaterProgress == progress, "Fresh anchor after modal load.");
        }
        Console.WriteLine("PASS actual native cancelled and invalid-slot load dialogs preserve water and timer state.");
    }

    private object StartMindControl()
    {
        Call("BuildWalls");
        var roster = NewRoster();
        Put("px", 44);
        Put("py", 183);
        Put("IsFull", true);
        Put("AControl", 3);
        Put("WPos", 6);
        var guard = Guard(roster, 2, 44, 184);
        Call("UseControler");
        Check((bool)Read("IsLaunchingControl") && (int)Read("AControl") == 2, "MCB launch and ammunition.");
        Put("controlLaunchTracker", 20);
        Call("ProjectControl");
        Check((bool)Read("IsControling") && (long)Read("WControl") == 2 && (int)Read("SControl") == 0 &&
            !(bool)Read("IsLaunchingControl"), "Successful native MCB impact.");
        Check((bool)guard.GetType().GetField("IsBeingControled", Members).GetValue(guard), "Guard takes control state.");
        return guard;
    }

    private bool MindActive { get { return (bool)Read("IsControling"); } }
    private int MindCheckpoint { get { return (int)Read("SControl"); } }
    private long MindProgress { get { return (long)Read("mindControlCheckpointProgress"); } }
    private void MindTick(long timestamp) { Call("EndControl", timestamp); }

    private void MindControlTiming()
    {
        var guard = StartMindControl();
        var health = guard.GetType().GetField("A", Members);
        var globals = assembly.GetType("th.THConstVars", true);
        foreach (float difficulty in new[] { 1f, 2f, 3f, 4f })
        {
            globals.GetField("Difficulty", Members).SetValue(null, difficulty);
            if (!MindActive) guard = StartMindControl();
            MindTick(0);
            long last = 0;
            for (int checkpoint = 1; checkpoint <= 61; checkpoint++)
            {
                long due = (checkpoint * 97 * frequency + 60) / 61;
                while (last + frequency / 7 < due - 1)
                {
                    last += frequency / 7;
                    MindTick(last);
                }
                MindTick(due - 1);
                Check(MindActive && MindCheckpoint == checkpoint - 1 && (int)health.GetValue(guard) == 500, "Before checkpoint " + checkpoint);
                MindTick(due);
                last = due;
                if (checkpoint < 61)
                    Check(MindActive && MindCheckpoint == checkpoint, "Checkpoint " + checkpoint);
            }
            Check(!MindActive && MindCheckpoint == 0 && (long)Read("WControl") == 0 && (int)health.GetValue(guard) == 0,
                "Exact 97-second release and death state.");
            guard.GetType().GetMethod("ChallDied", Members).Invoke(guard, null);
            Check((bool)guard.GetType().GetField("IsDeadValid", Members).GetValue(guard), "Normal death processing.");
        }
        guard = StartMindControl();
        MindTick(0);
        MindTick(frequency * 7 / 1000);
        MindTick(frequency * 19 / 1000);
        Check(MindProgress == frequency * 19 / 1000 * 61, "Fractional jitter.");
        MindTick(frequency * 269 / 1000);
        long before = MindProgress;
        MindTick(frequency * 520 / 1000);
        Check(MindProgress == before, "251 ms stall excluded.");
        Call("SuspendElapsedTiming");
        MindTick(50 * frequency);
        Check(MindProgress == before, "Pause/menu/load suspension preserves progress.");
        Put("WPos", 0);
        MindTick(50 * frequency + frequency / 10);
        Check(MindProgress > before && MindActive, "Other weapon does not suspend enchantment.");
        Put("WPos", 6);
        Check((bool)Call("inMindOfGuard"), "Reselect MCB retains target.");
        var enemy = Guard((Array)Read("challs"), 3, 45, 184);
        var move = guard.GetType().GetNestedType("ControlAction", Members);
        guard.GetType().GetMethod("ControlChall", Members).Invoke(guard, new[] { Enum.Parse(move, "east") });
        Check((int)guard.GetType().GetField("x", Members).GetValue(guard) == 45, "Controlled movement.");
        int ammo = (int)Read("AControl");
        long beforeAttack = MindProgress;
        Put("pressedActionButtonInLastTick", false);
        Call("UseWeapon");
        Check((int)health.GetValue(enemy) < 500 && (int)Read("AControl") == ammo &&
            MindActive && MindProgress == beforeAttack, "Controlled fire damages enemy without renewing or consuming a charge.");
        // Check dispatch eligibility without acquiring the physical keyboard.
        var keyLock = globals.GetField("CannotDoKeydown", Members);
        Call("SuspendElapsedTiming");
        Call("updateFrame");
        Check(Read("mindControlLastTimestamp") != null, "Eligible outer frame updates mind control.");
        Put("gameplayFrameActive", true);
        long nestedSample = (long)Read("mindControlLastTimestamp");
        long nestedProgress = MindProgress;
        Call("updateFrame");
        Check((long)Read("mindControlLastTimestamp") == nestedSample && MindProgress == nestedProgress, "Nested frame does not sample time.");
        var timer = (Timer)gameType.GetProperty("Timer1", Members).GetValue(game, null);
        int nestedCallbacks = 0;
        EventHandler observer = delegate
        {
            nestedCallbacks++;
            Check((long)Read("mindControlLastTimestamp") == nestedSample && MindProgress == nestedProgress, "Audio-pumped nested timer must not advance control.");
        };
        timer.Tick += observer;
        timer.Start();
        try
        {
            var audio = assembly.GetType("th.DXSound", true);
            audio.GetMethod("PlaySound", Members).Invoke(null, new object[] { Read("RadioSound"), true, false, false, 0, 0, "", true });
        }
        finally
        {
            timer.Stop();
            timer.Tick -= observer;
        }
        Check(nestedCallbacks > 0, "Native nested audio callbacks.");
        Console.WriteLine("PASS controlled movement and fire, {0} nested audio-pumped timer callbacks.", nestedCallbacks);
        Put("gameplayFrameActive", false);
        keyLock.SetValue(null, true);
        Call("updateFrame");
        Check(Read("mindControlLastTimestamp") == null && MindProgress == nestedProgress, "Input lock suspends timing.");
        Put("IsLaunchingNeedle", true);
        Put("needleTracker", 0);
        Call("updateFrame");
        Check(Read("mindControlLastTimestamp") != null, "Projectile exception allows timing.");
        Put("IsLaunchingNeedle", false);
        keyLock.SetValue(null, false);
        Call("pauseOrUnpauseGame");
        Call("updateFrame");
        Check(Read("mindControlLastTimestamp") == null && (bool)Read("IsInPauseState"), "Explicit pause.");
        Call("pauseOrUnpauseGame");
        Check(Read("mindControlLastTimestamp") == null && !(bool)Read("IsInPauseState"), "Resume starts fresh anchor.");
        Call("disableGameLoop");
        // Return to a controllable timestamp after the actual dispatch tests.
        MindTick(50 * frequency + frequency / 10);
        health.SetValue(guard, 0);
        long lastTick = 50 * frequency + frequency / 10;
        while (MindProgress + frequency / 10 * 61 < 97 * frequency)
        {
            MindTick(lastTick += frequency / 10);
            Check(MindActive, "Premature death must wait for checkpoint.");
        }
        MindTick(lastTick + frequency / 10);
        Check(!MindActive, "Death at next checkpoint.");
        Console.WriteLine("PASS all 61 exact thresholds on four difficulties, native activation/death, jitter, stall, suspend, weapon switching and delayed death.");
    }

    private void LiveMindControl()
    {
        var guard = StartMindControl();
        var timer = (Timer)gameType.GetProperty("Timer1", Members).GetValue(game, null);
        var watch = Stopwatch.StartNew();
        int callbacks = 0, checkpoints = 0;
        long firstSample = 0;
        double elapsed = 0;
        timer.Tick += delegate
        {
            callbacks++;
            if (firstSample == 0 && Read("mindControlLastTimestamp") != null)
                firstSample = (long)Read("mindControlLastTimestamp");
            checkpoints = Math.Max(checkpoints, MindCheckpoint);
            if (!MindActive)
            {
                elapsed = (Stopwatch.GetTimestamp() - firstSample) / (double)frequency;
                Check(firstSample != 0 && elapsed >= 97 && checkpoints == 60 &&
                    (int)guard.GetType().GetField("A", Members).GetValue(guard) == 0, "Native expiry threshold.");
                timer.Stop();
                Application.ExitThread();
            }
            if (watch.Elapsed.TotalSeconds > 125) throw new TimeoutException("Native mind control exceeded deadline.");
        };
        timer.Start();
        Application.Run();
        Check(elapsed >= 97, "Live expiry.");
        Console.WriteLine("PASS native Windows gameplay timer: {0:F3} seconds, {1} callbacks, {2} progress checkpoints plus final release.", elapsed, callbacks, checkpoints);
    }

    private void MindControlSaveRoundTrip()
    {
        string input = Environment.GetEnvironmentVariable("TH_SUPPLY_LEGACY_FIXTURE");
        if (string.IsNullOrEmpty(input)) throw new InvalidOperationException("Missing disposable save fixture.");
        Put("stuff", "nnothing.wav|nsnake.wav|nsword.wav|ncartrige.wav|nhealth.wav|nportal.wav|nvault.wav|nwall.wav|nchest.wav|npanel1.wav|nguard.wav|nbomb.wav|nwater.wav|nlaser.wav|nmissile.wav|nrmissile.wav|nglmissile.wav|nmine.wav|ncmine.wav|ngmine.wav|nreflector.wav|nmachine.wav|nmouse.wav|nnothing.wav|ncdoor.wav|nodoor.wav|ncldoor.wav|ngkey.wav|nbrutus.wav|ncontrol.wav".Split('|'));
        StartMindControl();
        MindTick(0);
        MindTick(frequency / 4);
        long progress = MindProgress;
        Call("disableGameLoop");
        try
        {
            Call("ReadSavedGame", input + ".missing");
            throw new InvalidOperationException("Missing save unexpectedly loaded.");
        }
        catch (TargetInvocationException ex)
        {
            if (!(ex.InnerException is FileNotFoundException)) throw;
        }
        MindTick(10 * frequency);
        Check(MindActive && MindProgress == progress && (long)Read("WControl") == 2, "Failed load retains target and fractional progress.");

        foreach (int checkpoint in new[] { 0, 30, 60 })
        {
            var saved = Call("ReadSavedGame", input);
            var type = saved.GetType();
            Action<string, object> set = (name, value) => type.GetField(name, Members).SetValue(saved, value);
            var guards = (Array)type.GetField("Guards", Members).GetValue(saved);
            var guard = guards.GetValue(2);
            var guardType = guard.GetType();
            guardType.GetField("A", Members).SetValue(guard, 50);
            guardType.GetField("IsDeadValid", Members).SetValue(guard, false);
            guardType.GetField("IsBeingControled", Members).SetValue(guard, true);
            set("IsControling", true);
            set("WControl", 2L);
            set("SControl", checkpoint);
            Call("ValidateSavedGame", saved);
            Call("PrepareSavedGame", saved);
            Call("InstallSavedGame", saved);
            Check(MindActive && MindCheckpoint == checkpoint && MindProgress == 0 && Read("mindControlLastTimestamp") == null,
                "Successful legacy load initializes fresh partial checkpoint.");
            string output = input + ".mind-roundtrip";
            var serialize = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), game, gameType.GetMethod("SerializeSave", Members));
            try
            {
                Call("WriteSaveTransaction", output, serialize);
                var loaded = Call("ReadSavedGame", output);
                Call("ValidateSavedGame", loaded);
                Call("PrepareSavedGame", loaded);
                Call("InstallSavedGame", loaded);
                Check(MindActive && MindCheckpoint == checkpoint && MindProgress == 0 && (long)Read("WControl") == 2,
                    "New save retained active control.");
            }
            finally { if (File.Exists(output)) File.Delete(output); }
            MindTick(0);
            long due = (97 * frequency + 60) / 61;
            for (long t = frequency / 4; t < due - 1; t += frequency / 4) MindTick(t);
            MindTick(due - 1);
            Check(MindActive && MindCheckpoint == checkpoint, "Loaded checkpoint before boundary.");
            MindTick(due);
            Check(checkpoint == 60 ? !MindActive : MindActive && MindCheckpoint == checkpoint + 1, "Loaded checkpoint advances or expires.");
        }
        Console.WriteLine("PASS failed-load preservation and actual legacy parser, staged installation, serialization and reload at checkpoints 0, 30 and 60.");
    }

    private Array NewRoster()
    {
        var roster = Array.CreateInstance(assembly.GetType("th.chall", true), 6);
        Put("challs", roster);
        Put("ChallAmount", 5);
        Put("x", 400);
        Put("y", 400);
        Put("px", 100);
        Put("py", 150);
        return roster;
    }

    private object Guard(Array roster, int slot, int x, int y)
    {
        var guard = Activator.CreateInstance(roster.GetType().GetElementType());
        roster.SetValue(guard, slot);
        guard.GetType().GetMethod("init", Members).Invoke(guard, new object[] { x, y, slot, 500, 1, 1, false });
        return guard;
    }

    private void Death(object guard)
    {
        guard.GetType().GetField("A", Members).SetValue(guard, 0);
        guard.GetType().GetMethod("ChallDied", Members).Invoke(guard, null);
    }

    private void Collection()
    {
        Call("BuildWalls");
        var roster = NewRoster();
        Reset(60000);
        Tick(0);
        Reset(12345);
        Put("px", 44);
        Put("py", 184);
        Put("h", 500);
        Call("Determine");
        Check((int)Read("h") == 505 && grid[44, 184] == 0 && terrain[44, 184] == 0 && Progress == 12345, "Collected layers and progress.");
        var guard = Guard(roster, 2, 44, 184);
        guard.GetType().GetMethod("Move", Members).Invoke(guard, null);
        Check(grid[44, 184] == 0 && terrain[44, 184] == 0, "Guard movement resurrected the pack.");
        Call("Determine");
        Check((int)Read("h") == 505, "Duplicate pickup.");
        var other = Guard(roster, 3, 44, 184);
        Death(other);
        Check(grid[44, 184] == 0 && terrain[44, 184] == 0, "Guard death resurrected the pack.");
        Reset(60000);
        Tick(0);
        Check(terrain[44, 184] == 4, "Scheduled replenishment.");
        Console.WriteLine("PASS collection, native guard movement and death, no early reappearance.");
    }

    private void Occupancy()
    {
        Call("BuildWalls");
        var roster = NewRoster();
        var first = Guard(roster, 2, 44, 184);
        var second = Guard(roster, 3, 44, 184);
        var controlled = Guard(roster, 4, 45, 184);
        controlled.GetType().GetField("IsBeingControled", Members).SetValue(controlled, true);
        Call("RestoreOpponentTile", controlled);
        Reset(60000);
        Tick(0);
        Check(grid[44, 184] == 10 && terrain[44, 184] == 4, "Occupied restock.");
        Check(grid[45, 184] == 4 && terrain[45, 184] == 4, "Controlled guard is not an enemy marker.");
        var args = new object[] { 44, 184, 0 };
        Check((int)Call("AudientTile", args) == 10 && (int)args[2] == 4, "Audient identifies opponent over pack.");
        Check(ReferenceEquals(first, Call("FindNeedleTarget", 44, 184)), "Weapon target order.");
        Put("px", 44); Put("py", 184);
        Call("TargetBeep");
        Check(((DirectSoundSecondaryBuffer8)Read("TargetSound")).GetStatus() != 0, "Target beeper starts.");
        Put("ALaser", 2);
        Call("ShootLaser");
        Check((int)Read("ALaser") == 1 &&
            (int)first.GetType().GetField("A", Members).GetValue(first) < 500 &&
            (int)second.GetType().GetField("A", Members).GetValue(second) == 500, "Laser hits priority opponent.");
        Death(first);
        Check(grid[44, 184] == 10 && ReferenceEquals(second, Call("FindNeedleTarget", 44, 184)), "Overlapping opponent survives.");
        Death(second);
        Check(grid[44, 184] == 4 && terrain[44, 184] == 4, "Last opponent reveals pack.");
        Call("TargetBeep");
        Check(((DirectSoundSecondaryBuffer8)Read("TargetSound")).GetStatus() == 0, "Target beeper stops.");
        var action = controlled.GetType().GetNestedType("ControlAction", Members);
        controlled.GetType().GetMethod("ControlChall", Members).Invoke(controlled, new[] { Enum.Parse(action, "north") });
        Check(grid[45, 184] == 4 && terrain[45, 184] == 4, "Controlled guard movement preserves pack.");
        Check(PackCount() == 45, "All 45 packs available.");
        var moving = Guard(roster, 2, 44, 184);
        Reset(60000);
        Tick(0);
        Check(grid[44, 184] == 10 && PackCount() == 44 && Progress == 0, "Repeat restock with live guard.");
        moving.GetType().GetMethod("Move", Members).Invoke(moving, null);
        Check(grid[44, 184] == 4 && terrain[44, 184] == 4, "Last opponent moving away reveals pack.");
        Console.WriteLine("PASS restocking, overlapping opponents, controlled guard, needle resolution, Audient, deaths and repeated batches.");
    }

    private void LegacySupplyStates()
    {
        var roster = NewRoster();
        Guard(roster, 1, 100, 150);
        Guard(roster, 2, 44, 184);
        var controlled = Guard(roster, 3, 45, 184);
        controlled.GetType().GetField("IsBeingControled", Members).SetValue(controlled, true);
        var saved = Activator.CreateInstance(gameType.GetNestedType("SavedGame", Members), true);
        Action<string, object> set = (name, value) => saved.GetType().GetField(name, Members).SetValue(saved, value);
        var visible = (int[,])grid.Clone();
        var underlying = (int[,])terrain.Clone();
        visible[43, 184] = 0; underlying[43, 184] = 0;
        visible[44, 184] = 4; underlying[44, 184] = 4;
        visible[45, 184] = 0; underlying[45, 184] = 4;
        visible[46, 184] = 10; underlying[46, 184] = 4;
        set("VisibleGrid", visible); set("Terrain", underlying); set("Guards", roster);
        set("IsControling", true); set("WControl", 3L);
        Call("PrepareSavedOccupancy", saved);
        Check(underlying[43, 184] == 0, "Collected terrain remains empty.");
        Check(visible[44, 184] == 10 && underlying[44, 184] == 4, "Unambiguous overwritten marker.");
        Check(visible[45, 184] == 0 && underlying[45, 184] == 4, "Ambiguous controlled state retained.");
        Check(visible[46, 184] == 10 && underlying[46, 184] == 4, "Ambiguous stale marker retained.");
        Console.WriteLine("PASS staged legacy supply tiles, including ambiguous cases.");
    }

    // Supply the path to a disposable legacy save, never a player's live save.
    private void SaveRoundTrip()
    {
        string input = Environment.GetEnvironmentVariable("TH_SUPPLY_LEGACY_FIXTURE");
        if (string.IsNullOrEmpty(input)) throw new InvalidOperationException("Missing disposable save fixture.");
        Put("stuff", "nnothing.wav|nsnake.wav|nsword.wav|ncartrige.wav|nhealth.wav|nportal.wav|nvault.wav|nwall.wav|nchest.wav|npanel1.wav|nguard.wav|nbomb.wav|nwater.wav|nlaser.wav|nmissile.wav|nrmissile.wav|nglmissile.wav|nmine.wav|ncmine.wav|ngmine.wav|nreflector.wav|nmachine.wav|nmouse.wav|nnothing.wav|ncdoor.wav|nodoor.wav|ncldoor.wav|ngkey.wav|nbrutus.wav|ncontrol.wav".Split('|'));
        var saved = Call("ReadSavedGame", input);
        Call("ValidateSavedGame", saved);
        var savedType = saved.GetType();
        var underlying = (int[,])savedType.GetField("Terrain", Members).GetValue(saved);
        var visible = (int[,])savedType.GetField("VisibleGrid", Members).GetValue(saved);
        underlying[43, 181] = visible[43, 181] = 0;
        underlying[43, 182] = visible[43, 182] = 4;
        savedType.GetField("SGen", Members).SetValue(saved, 23456);
        Call("PrepareSavedGame", saved);
        Call("InstallSavedGame", saved);
        Check(Progress == 23456, "Legacy progress.");
        string output = input + ".roundtrip";
        var serialize = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), game, gameType.GetMethod("SerializeSave", Members));
        try
        {
            Call("WriteSaveTransaction", output, serialize);
            var loaded = Call("ReadSavedGame", output);
            Call("ValidateSavedGame", loaded);
            Call("PrepareSavedGame", loaded);
            Call("InstallSavedGame", loaded);
            var finalTerrain = (int[,])Read("BGrid");
            Check(finalTerrain[43, 181] == 0 && finalTerrain[43, 182] == 4 && Progress == 23456, "New save retains collected and ambiguous packs and timing.");
        }
        finally { if (File.Exists(output)) File.Delete(output); }
        Console.WriteLine("PASS actual legacy parser, staged installation, serializer and new save reload.");
    }

    private void Accelerated()
    {
        Call("BuildWalls");
        for (int x = 43; x <= 47; x++)
            for (int y = 181; y <= 189; y++)
                Check(grid[x, y] == 0, "The initial supply room must be empty.");

        Reset(0);
        Tick(0);
        for (int i = 1; i < 2400; i++) Tick(i * frequency / 4);
        Check(PackCount() == 0 && Progress == 59975, "Early first restock.");
        Tick(600 * frequency);
        var radio = Read("RadioSound");
        Check(PackCount() == 45 && Progress == 0, "First batch.");
        string asset = (string)assembly.GetType("th.THConstVars", true).GetField("string_0", Members).GetValue(null);
        Check(Path.GetFileName(asset).Equals("r1.wav", StringComparison.OrdinalIgnoreCase), "TSS notification.");

        Put("px", 44);
        Put("py", 184);
        Call("Determine");
        Check((int)Read("h") == 505 && grid[44, 184] == 0 && Progress == 0, "Pickup and timer continuity.");
        Put("px", 100);
        Put("py", 150);
        for (int i = 1; i < 2400; i++) Tick(600 * frequency + i * frequency / 4);
        Check(PackCount() == 44 && ReferenceEquals(radio, Read("RadioSound")), "Early second restock.");
        Tick(1200 * frequency);
        Check(PackCount() == 45 && !ReferenceEquals(radio, Read("RadioSound")), "Second batch.");

        Reset(59998);
        Tick(0);
        Tick(frequency * 7 / 1000);
        Tick(frequency * 19 / 1000);
        Check(Progress == 59999, "Fractional progress across jitter.");
        Tick(frequency * 27 / 1000);
        Check(Elapsed == frequency * 7 / 1000, "Remainder after threshold.");
        Tick(frequency * 277 / 1000);
        Check(Elapsed == frequency * 257 / 1000, "250 ms stall threshold.");
        Tick(frequency * 528 / 1000);
        Tick(10000 * frequency);
        Check(Elapsed == frequency * 257 / 1000, "Long stalls must be excluded.");

        Call("disableGameLoop");
        Tick(20000 * frequency);
        Check(Elapsed == frequency * 257 / 1000, "Suspended clock has a fresh anchor.");

        foreach (int legacy in new[] { 0, 12345, 30000, 59999, 60000 })
        {
            Reset(legacy);
            Check(Progress == legacy && Elapsed == legacy * frequency / 100 &&
                Read("supplyRestockLastTimestamp") == null, "Legacy progress " + legacy);
        }
        Tick(0);
        radio = Read("RadioSound");
        Check(Progress == 0, "Legacy due boundary.");
        Tick(0);
        Check(ReferenceEquals(radio, Read("RadioSound")), "Duplicate restock.");
        Console.WriteLine("PASS accelerated supply timing, pickups, jitter, stalls and legacy progress.");
    }

    private void LiveTimer()
    {
        // Do not acquire the keyboard or activate guards. Timer1 still executes the game's outer frame.
        Reset(0);
        var timer = (Timer)gameType.GetProperty("Timer1", Members).GetValue(game, null);
        var watch = Stopwatch.StartNew();
        int callbacks = 0;
        long firstSample = 0;
        double restockedAt = 0;
        object restockRadio = null;
        timer.Tick += delegate
        {
            callbacks++;
            if (firstSample == 0 && Read("supplyRestockLastTimestamp") != null)
                firstSample = (long)Read("supplyRestockLastTimestamp");
            if (restockedAt == 0 && grid[43, 181] == 4)
            {
                restockedAt = watch.Elapsed.TotalSeconds;
                restockRadio = Read("RadioSound");
                double elapsed = (Stopwatch.GetTimestamp() - firstSample) / (double)frequency;
                Check(elapsed >= 600 && PackCount() == 45, "Native restock threshold.");
                Console.WriteLine("Restocked after {0:F3} seconds, {1} callbacks, 45 packs.", elapsed, callbacks);
            }
            if (restockedAt != 0 && watch.Elapsed.TotalSeconds > restockedAt + 2)
            {
                Check(ReferenceEquals(restockRadio, Read("RadioSound")), "Duplicate native restock.");
                timer.Stop();
                Application.ExitThread();
            }
            if (watch.Elapsed.TotalSeconds > 750)
                throw new TimeoutException("Native restock exceeded test deadline.");
        };
        timer.Start();
        Application.Run();
        Check(restockedAt > 0, "No native restock.");
        Console.WriteLine("PASS real Windows timer delivery.");
    }

    private int PackCount()
    {
        int count = 0;
        for (int x = 43; x <= 47; x++)
            for (int y = 181; y <= 189; y++)
                if (grid[x, y] == 4 && terrain[x, y] == 4) count++;
        return count;
    }

    private void Reset(int progress) { Call("RestoreSupplyRestockTiming", progress); }
    private void Tick(long timestamp) { Call("GenHealth", timestamp); }
    private int Progress { get { return (int)Read("SGen"); } }
    private long Elapsed { get { return (long)Read("supplyRestockElapsedTicks"); } }
    private object Read(string name) { return gameType.GetField(name, Members).GetValue(game); }
    private void Put(string name, object value) { gameType.GetField(name, Members).SetValue(game, value); }
    private object Call(string name, params object[] args) { return gameType.GetMethod(name, Members).Invoke(game, args); }
    private static void Check(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
}
