using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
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
            throw new ArgumentException("Usage: SupplyTimingTests.exe <game exe> <sounds directory> [--live|--collection|--occupancy|--defects|--save|--mind|--mind-live|--mind-save]");

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        using (var window = new Form())
        {
            var test = new SupplyTimingTests(Path.GetFullPath(args[0]), Path.GetFullPath(args[1]), window.Handle);
            switch (args.Length == 3 ? args[2] : "")
            {
                case "--live": test.LiveTimer(); break;
                case "--collection": test.Collection(); break;
                case "--occupancy": test.Occupancy(); break;
                case "--defects": test.Collection(); test.Occupancy(); test.LegacySupplyStates(); break;
                case "--save": test.SaveRoundTrip(); break;
                case "--mind": test.MindControlTiming(); break;
                case "--mind-live": test.LiveMindControl(); break;
                case "--mind-save": test.MindControlSaveRoundTrip(); break;
                case "": test.Accelerated(); break;
                default: throw new ArgumentException("Unknown test mode.");
            }
        }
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
