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
            throw new ArgumentException("Usage: SupplyTimingTests.exe <game exe> <sounds directory> [--live|--collection|--occupancy|--defects|--save]");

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
                case "": test.Accelerated(); break;
                default: throw new ArgumentException("Unknown test mode.");
            }
        }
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
