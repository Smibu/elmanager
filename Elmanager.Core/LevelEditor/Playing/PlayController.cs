using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Elmanager.ElmaPrimitives;
using Elmanager.Geometry;
using Elmanager.Lev;
using Elmanager.LevelEditor.Input;
using Elmanager.Physics;
using Elmanager.Rendering;
using Elmanager.Rendering.Camera;

namespace Elmanager.LevelEditor.Playing;

public class PlayController
{
    private readonly IGameLoopRunner _loopRunner;
    private PlaySession _session = new PlaySession.Stopped(null);
    private bool PlayingStopRequested { get; set; }
    private bool PlayingRestartRequested { get; set; }

    private union PlaySession(PlaySession.Stopped, PlaySession.Playing, PlaySession.Paused)
    {
        public record Stopped(Driver? LastDriver);

        public record Playing(Ride Ride);

        public record Paused(Ride Ride, bool RestartOnResume);
    }

    private sealed class Ride(Engine engine, Driver driver)
    {
        public Engine Engine { get; } = engine;
        public Driver Driver { get; set; } = driver;
    }

    public PlayController(IGameLoopRunner loopRunner)
    {
        _loopRunner = loopRunner;
    }

    public PlaySettings Settings
    {
        get => _settings;
        set
        {
            _settings = value;
            SetInvulnerability();
        }
    }

    private void SetInvulnerability()
    {
        if (ActiveRide is { } ride)
        {
            ride.Engine.Invulnerable = _settings.DyingBehavior == DyingBehavior.BeInvulnerable ||
                                       CurrentBodyPart is not null;
        }
    }

    public bool PlayingOrPaused => _session is not PlaySession.Stopped;

    public bool Playing => _session is PlaySession.Playing;

    public void Pause()
    {
        if (_session is PlaySession.Playing playing)
        {
            SetPaused(playing.Ride, false);
        }
    }

    public void Resume()
    {
        if (_session is not PlaySession.Paused paused)
        {
            return;
        }

        _session = new PlaySession.Playing(paused.Ride);
        var driver = paused.Ride.Driver;
        if (driver.Condition == DriverCondition.Dead && paused.RestartOnResume)
        {
            PlayingRestartRequested = true;
        }
        else
        {
            driver.Condition = DriverCondition.Alive;
            _timer.Start();
        }
    }

    public void CancelRestartOnResume()
    {
        if (_session is PlaySession.Paused { RestartOnResume: true } paused)
        {
            _session = paused with { RestartOnResume = false };
        }
    }

    private void SetPaused(Ride ride, bool restartOnResume)
    {
        _session = new PlaySession.Paused(ride, restartOnResume);
        _timer.Stop();
    }

    private Ride? ActiveRide => _session switch
    {
        PlaySession.Stopped => null,
        PlaySession.Playing playing => playing.Ride,
        PlaySession.Paused paused => paused.Ride
    };

    private readonly InputKeys _keys = new();
    public bool FollowDriver { get; set; }
    public (int, int)? ResetViewPortRequested { get; set; }
    private TaggedBodyPart? _currentBodyPart;
    private PlaySettings _settings = new();
    private readonly Stopwatch _timer = new();
    private Task? _playTask;
    private VectorMark _playerSelection;
    public readonly PlayerRenderOpts RenderOptsLgr = new(Color.Black, true, true, false);
    public readonly PlayerRenderOpts RenderOptsFrame = new(Color.Black, true, false, false);
    private Driver? _savedDriverState;
    private SaveLoadRequest _saveLoadRequest = SaveLoadRequest.None;

    private enum SaveLoadRequest
    {
        None,
        Save,
        Load,
    }

    public Driver? Driver => _session switch
    {
        PlaySession.Stopped stopped => stopped.LastDriver,
        PlaySession.Playing playing => playing.Ride.Driver,
        PlaySession.Paused paused => paused.Ride.Driver
    };

    public Driver? ActiveDriver => ActiveRide?.Driver;

    public TaggedBodyPart? GetNearestDriverBodyPart(Vector p, double limit) =>
        ActiveDriver?.BodyParts().OrderBy(bp => bp.Position.Dist(p)).FirstOrDefault(bp =>
            bp.Position.Dist(p) < Math.Max(OpenGlLgr.ObjectRadius, limit));

    public VectorMark PlayerSelection
    {
        get => _playerSelection;
        set
        {
            _playerSelection = value;
            if (value == VectorMark.Selected)
            {
                FollowDriver = false;
            }
        }
    }

    public TaggedBodyPart? CurrentBodyPart
    {
        get => _currentBodyPart;
        set
        {
            _currentBodyPart = value;
            FollowDriver = false;
            SetInvulnerability();
        }
    }

    public bool Paused => _session is PlaySession.Paused;

    public void UpdateGravity(AppleType apple)
    {
        if (ActiveDriver is not { } driver)
        {
            return;
        }

        driver.GravityDirection = apple switch
        {
            AppleType.Normal => driver.GravityDirection,
            AppleType.GravityUp => GravityDirection.Up,
            AppleType.GravityDown => GravityDirection.Down,
            AppleType.GravityLeft => GravityDirection.Left,
            AppleType.GravityRight => GravityDirection.Right,
            _ => throw new ArgumentOutOfRangeException()
        };
    }

    public void UpdateInputKeys(IKeyboardState keyboard)
    {
        _keys.Gas = keyboard.IsKeyDown(Settings.Gas);
        _keys.Brake = keyboard.IsKeyDown(Settings.Brake) || keyboard.IsKeyDown(Settings.BrakeAlias);
        _keys.LeftVolt = keyboard.IsKeyDown(Settings.LeftVolt);
        _keys.RightVolt = keyboard.IsKeyDown(Settings.RightVolt);
        _keys.AloVolt = keyboard.IsKeyDown(Settings.AloVolt);
        _keys.Turn = keyboard.IsKeyDown(Settings.Turn);
        if (_keys.IsAnyDown && Settings.FollowDriverOption == FollowDriverOption.WhenPressingKey &&
            CurrentBodyPart is null)
        {
            FollowDriver = true;
        }
        if (keyboard.IsKeyDown(Settings.Save))
        {
            _saveLoadRequest = SaveLoadRequest.Save;
        }
        else if (keyboard.IsKeyDown(Settings.Load) && _savedDriverState != null)
        {
            _saveLoadRequest = SaveLoadRequest.Load;
        }
        else if (keyboard.IsKeyDown(Settings.EscAlias))
        {
            PlayingStopRequested = true;
        }
    }

    public void UpdateEngine(Level lev)
    {
        ActiveRide?.Engine.InitPolysAndObjects(lev.Polygons, lev.Objects, new ElmaEdgeTree());
        CancelRestartOnResume();
    }

    public void NotifyDeletedApples(HashSet<int> deletedApples)
    {
        ActiveDriver?.TakenApples.RemoveWhere(deletedApples.Contains);
    }

    public event Action? PlayingPaused;

    public async Task BeginLoop(Level lev, ElmaRenderer renderer, ZoomController zoomCtrl,
        Action? render = null, Action<HashSet<int>>? updateFadedObjects = null)
    {
        updateFadedObjects ??= takenApples => renderer.UpdateFadedObjects(lev, takenApples);
        var playTask = BeginLoopImpl(lev, renderer, zoomCtrl, render, updateFadedObjects);
        _playTask = playTask;
        try
        {
            await playTask;
        }
        finally
        {
            _playTask = null;
        }
    }

    private async Task WaitUntilStop()
    {
        if (_playTask is not null)
        {
            await _playTask;
        }
    }

    public async Task StopPlaying()
    {
        PlayingStopRequested = true;
        await WaitUntilStop();
    }

    public async Task NotifyLevelChanged()
    {
        await StopPlaying();
        _savedDriverState = null;
    }

    private async Task BeginLoopImpl(Level lev, ElmaRenderer renderer,
        ZoomController zoomCtrl, Action? render, Action<HashSet<int>> updateFadedObjects)
    {
        var engine = new Engine(lev.Polygons, lev.Objects, new ElmaEdgeTree());
        var ride = new Ride(engine, engine.InitDriver());
        var maxPhysStep = new ElmaTime(0.0055);
        var rec = new RideRecorder();
        _timer.Reset();
        _session = new PlaySession.Playing(ride);
        SetInvulnerability();
        _timer.Start();
        PlayingStopRequested = false;
        PlayingRestartRequested = false;
        FollowDriver = Settings.FollowDriverOption == FollowDriverOption.WhenPressingKey;
        PlayerSelection = VectorMark.None;
        var rnd = new Random();
        var maxFpsVariation = Settings.PhysicsFps / 10;
        var physElapsed = 0.0;
        int lastTakenApplesCount = -1;

        void RestartPlaying()
        {
            ride.Driver = engine.InitDriver();
            updateFadedObjects(ride.Driver.TakenApples);
            physElapsed = 0.0;
            _timer.Restart();
        }

        void ProcessFrame()
        {
            var elapsed = _timer.ElapsedMilliseconds;
            while (physElapsed < elapsed)
            {
                var fps = Settings.ConstantFps
                    ? Settings.PhysicsFps
                    : Math.Min(Settings.PhysicsFps + rnd.NextInt64(-maxFpsVariation, maxFpsVariation), 1000);
                var step = ElmaTime.FromMilliSeconds(1000.0 / fps);
                if (step > maxPhysStep)
                {
                    step = maxPhysStep;
                }

                try
                {
                    engine.NextFrame(ride.Driver, _keys, rec, step);
                }
                catch (IndexOutOfRangeException)
                {
                    ride.Driver.OutOfBounds = true;
                    break;
                }

                physElapsed += step.ToMilliSeconds();
            }

            if (ResetViewPortRequested is var (w, h))
            {
                renderer.ResetViewport(w, h);
                ResetViewPortRequested = null;
            }

            if (CurrentBodyPart != null)
            {
                ride.Driver.SetPosition(CurrentBodyPart, Paused);
            }

            if (ride.Driver.Condition == DriverCondition.Finished)
            {
                PlayingStopRequested = true;
            }

            if (PlayingRestartRequested)
            {
                PlayingRestartRequested = false;
                RestartPlaying();
            }

            if (ride.Driver.Bugged || ride.Driver.Condition == DriverCondition.Dead)
            {
                if (_savedDriverState is null)
                {
                    switch (Settings.DyingBehavior)
                    {
                        case DyingBehavior.PausePlaying when !ride.Driver.Bugged:
                            if (!Paused)
                            {
                                SetPaused(ride, true);
                                PlayingPaused?.Invoke();
                            }

                            break;
                        case DyingBehavior.RestartPlaying:
                            RestartPlaying();
                            break;
                        case DyingBehavior.BeInvulnerable when !ride.Driver.Bugged:
                            // Should be unreachable.
                            break;
                        default:
                            PlayingStopRequested = true;
                            break;
                    }
                }
                else
                {
                    _saveLoadRequest = SaveLoadRequest.Load;
                }
            }

            if (ride.Driver.TakenApples.Count != lastTakenApplesCount)
            {
                updateFadedObjects(ride.Driver.TakenApples);
                lastTakenApplesCount = ride.Driver.TakenApples.Count;
            }

            switch (_saveLoadRequest)
            {
                case SaveLoadRequest.Save:
                    _savedDriverState = ride.Driver.Clone();
                    _saveLoadRequest = SaveLoadRequest.None;
                    break;
                case SaveLoadRequest.Load when _savedDriverState is not null:
                    ride.Driver = _savedDriverState.Clone();
                    updateFadedObjects(ride.Driver.TakenApples);
                    _saveLoadRequest = SaveLoadRequest.None;
                    break;
            }

            if (FollowDriver)
            {
                zoomCtrl.CenterX = ride.Driver.Body.Location.X;
                zoomCtrl.CenterY = ride.Driver.Body.Location.Y;
            }

            render?.Invoke();
        }

        _timer.Restart();
        try
        {
            await _loopRunner.Run(() => PlayingStopRequested, (Action)ProcessFrame);
        }
        finally
        {
            updateFadedObjects([]);
            _session = new PlaySession.Stopped(ride.Driver);
            _timer.Stop();
            PlayingStopRequested = false;
            PlayingRestartRequested = false;
        }
    }
}
