using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using N = Noesis;

namespace OrbitalCommand;

public sealed partial class ShipViewModel : ObservableObject {
    public Vessel Vessel { get; }
    public string Name => Vessel.Name;
    public string Role => Vessel.Role.ToUpperInvariant( );
    public string Status => Vessel.Mission switch {
        Mission.Survey => $"SURVEY  {Vessel.Survey:P0}", Mission.Patrol => "PATROL", Mission.Return => "RETURNING", _ => "IN ORBIT"
    };
    public string Distance => $"{Vessel.Radius * 6400:N0} km";
    public float Progress => Vessel.Survey * 100;
    public float ScreenX { get; private set; }
    public float ScreenY { get; private set; }
    public N.Visibility MarkerVisibility { get; private set; } = N.Visibility.Collapsed;
    public string MarkerText => $"◇  {Name[4..]}";
    readonly Action<ShipViewModel> _select;
    [RelayCommand]
    void Select( ) => _select( this );
    public ShipViewModel( Vessel vessel, Action<ShipViewModel> select ) { Vessel = vessel; _select = select; }
    public void Refresh( ) { OnPropertyChanged( nameof(Status) ); OnPropertyChanged( nameof(Distance) ); OnPropertyChanged( nameof(Progress) ); }
    public ScreenViewport LabelBounds { get; private set; }
    public float AnchorX { get; private set; }
    public float AnchorY { get; private set; }
    public float LeaderX => ScreenX - AnchorX;
    public float LeaderY => ScreenY - AnchorY + 10;
    public void PlaceLabel( System.Numerics.Vector2 anchor, ScreenViewport bounds, float scale, bool visible ) {
        float x = MathF.Round( bounds.X ) / scale, y = MathF.Round( bounds.Y ) / scale;
        float ax = MathF.Round( anchor.X ) / scale, ay = MathF.Round( anchor.Y ) / scale;
        LabelBounds = bounds;
        if ( ScreenX != x ) { ScreenX = x; OnPropertyChanged( nameof(ScreenX) ); OnPropertyChanged( nameof(LeaderX) ); }
        if ( ScreenY != y ) { ScreenY = y; OnPropertyChanged( nameof(ScreenY) ); OnPropertyChanged( nameof(LeaderY) ); }
        if ( AnchorX != ax ) { AnchorX = ax; OnPropertyChanged( nameof(AnchorX) ); OnPropertyChanged( nameof(LeaderX) ); }
        if ( AnchorY != ay ) { AnchorY = ay; OnPropertyChanged( nameof(AnchorY) ); OnPropertyChanged( nameof(LeaderY) ); }
        var visibility = visible ? N.Visibility.Visible : N.Visibility.Collapsed;
        if ( MarkerVisibility != visibility ) { MarkerVisibility = visibility; OnPropertyChanged( nameof(MarkerVisibility) ); }
    }

}

public sealed class LogEntry {
    public required string Time { get; init; }
    public required string Message { get; init; }
}

public sealed partial class CommandDeck : ObservableObject {
    public Simulation Simulation { get; } = new( );
    public ObservableCollection<PlanetMarker> PlanetMarkers { get; } = [];
    private IReadOnlyList<PlanetState> _planetStates = [];
    private bool _solarMap, _innerSolarMap = true;
    private string _solarStatus = "No Horizons cache. Run eng/assets/fetch-horizons.py and rebuild.";
    public string SolarStatus { get => _solarStatus; private set => SetProperty( ref _solarStatus, value ); }
    public N.Visibility SolarMapVisibility => _solarMap ? N.Visibility.Visible : N.Visibility.Collapsed;
    public string SolarMapButton => _solarMap ? "LOCAL" : "SOL";
    public string SolarScaleButton => _innerSolarMap ? "OUTER SYSTEM" : "INNER SYSTEM";
    public string SolarScaleText => _innerSolarMap ? "Linear scale: ±1.8 AU" : "Linear scale: ±32 AU";
    private void LoadSolarSnapshot( ) {
        try {
            _planetStates = SolarSystemSnapshot.Load( Path.Combine( AppContext.BaseDirectory, "Data", "horizons.csv" ) );
            SolarStatus = FormattableString.Invariant( $"NASA/JPL Horizons · JD {_planetStates[0].JulianDateTdb:F5} TDB · heliocentric ecliptic XY" );
            UpdatePlanetMarkers( );
        } catch ( Exception e ) when ( e is IOException or InvalidDataException or UnauthorizedAccessException or FormatException or OverflowException ) {
            _planetStates = []; PlanetMarkers.Clear( );
            SolarStatus = "Horizons cache unavailable. Run eng/assets/fetch-horizons.py and rebuild. " + e.Message;
        }
    }
    private void UpdatePlanetMarkers( ) {
        PlanetMarkers.Clear( );
        if ( _planetStates.Count == 0 ) return;
        double extent = _innerSolarMap ? 1.8 : 32.0;
        const double radius = 250;
        foreach ( PlanetState state in _planetStates ) {
            if ( Math.Abs( state.X ) > extent || Math.Abs( state.Y ) > extent ) continue;
            double distance = Math.Sqrt( state.X * state.X + state.Y * state.Y + state.Z * state.Z );
            PlanetMarkers.Add( new( state.Name, (float)(280 + state.X / extent * radius - 4),
                (float)(280 - state.Y / extent * radius - 4), FormattableString.Invariant( $"{distance:F2} AU" ) ) );
        }
    }

    public OrbitCamera Camera { get; } = new( );
    public ObservableCollection<ShipViewModel> Ships { get; } = [];
    public ObservableCollection<LogEntry> Events { get; } = [];
    private ShipViewModel _selected = null!;
    private string _performance = "Initializing renderer…";
    public ShipViewModel SelectedShip { get => _selected; set { if ( value is not null && SetProperty( ref _selected, value ) ) { OnPropertyChanged( nameof(SelectionIndex) ); } } }
    public int SelectionIndex => Ships.IndexOf( SelectedShip );
    [ObservableProperty]
    [NotifyPropertyChangedFor( nameof(PauseText) )]
    public partial bool Paused { get; set; }
    partial void OnPausedChanged( bool value ) => Simulation.Paused = value;
    public string PauseText => Paused ? "▶  RESUME" : "Ⅱ  PAUSE";
    [ObservableProperty]
    public partial bool FollowSelection { get; set; }
    private float _interfaceScale = 1;
    public float InterfaceScale { get => _interfaceScale; set { if ( SetProperty( ref _interfaceScale, Math.Clamp( value, 0.8f, 1.5f ) ) ) OnPropertyChanged( nameof(InterfaceScaleText) ); } }
    public string InterfaceScaleText => $"{InterfaceScale:P0}";
    [ObservableProperty]
    public partial bool AutoCamera { get; set; }
    [ObservableProperty]
    public partial bool ShowOrbits { get; set; } = true;
    [ObservableProperty]
    public partial bool ShowLabels { get; set; } = true;
    [ObservableProperty]
    public partial float Exposure { get; set; } = 1.15f;
    [ObservableProperty]
    public partial float Atmosphere { get; set; } = 1;
    [ObservableProperty]
    [NotifyPropertyChangedFor( nameof(SpeedText) )]
    public partial float Speed { get; set; } = 1;
    partial void OnSpeedChanged( float value ) => Simulation.Speed = value;
    public string SpeedText => $"{Speed:F1}×";
    public string Credits => $"{Simulation.Credits:N0}";
    public string Research => $"{Simulation.Science:N0}";
    public string FleetCount => $"{Ships.Count:00} / 08";
    public string Clock => "T+ " + TimeSpan.FromSeconds( Simulation.Time ).ToString( @"hh\:mm\:ss" );
    [ObservableProperty]
    public partial string CallSign { get; set; } = "ARKAEN / ORBITAL CONTROL";
    public string Performance { get => _performance; private set => SetProperty( ref _performance, value ); }
    [ObservableProperty]
    public partial string Adapter { get; set; } = "";
    [ObservableProperty]
    public partial N.Visibility BriefingVisibility { get; set; } = N.Visibility.Collapsed;
    public event Action? ToggleFullscreen;
    private double _notifyTime, _statsTime;
    private int _frames;
    public uint LastBatches { get; private set; }

    public CommandDeck( ) {
        foreach ( var ship in Simulation.Vessels ) Ships.Add( new( ship, Select ) );
        _selected = Ships[0];
        Simulation.Event += AddEvent;
        AddEvent( "Kepler Anchorage online. Fleet telemetry synchronized." );
        AddEvent( "Select a vessel, then survey the outer ring or engage patrol." );
    }

    [RelayCommand]
    void SolarMap( ) {
        _solarMap = !_solarMap;
        if ( _solarMap ) LoadSolarSnapshot( );
        OnPropertyChanged( nameof(SolarMapVisibility) ); OnPropertyChanged( nameof(SolarMapButton) );
    }
    [RelayCommand]
    void SolarScale( ) {
        _innerSolarMap = !_innerSolarMap; UpdatePlanetMarkers( );
        OnPropertyChanged( nameof(SolarScaleButton) ); OnPropertyChanged( nameof(SolarScaleText) );
    }
    [RelayCommand]
    void Pause( ) => Paused = !Paused;
    [RelayCommand]
    void Survey( ) => Simulation.Order( SelectedShip.Vessel, Mission.Survey );
    [RelayCommand]
    void Patrol( ) => Simulation.Order( SelectedShip.Vessel, Mission.Patrol );
    [RelayCommand]
    void Recall( ) => Simulation.Order( SelectedShip.Vessel, Mission.Return );
    [RelayCommand]
    void Focus( ) {
        var position = SelectedShip.Vessel.Position;
        Camera.Target = position; Camera.Distance = 2.8f;
        Camera.Yaw = MathF.Atan2( position.X, position.Z ); Camera.Pitch = 0.24f;
        AutoCamera = false; FollowSelection = true;
    }
    [RelayCommand]
    void ResetCamera( ) { Camera.Reset( ); FollowSelection = false; AutoCamera = false; }
    [RelayCommand]
    void IncreaseUi( ) => InterfaceScale += 0.1f;
    [RelayCommand]
    void DecreaseUi( ) => InterfaceScale -= 0.1f;
    bool CanLaunch( ) => Simulation.Vessels.Count < 8 && Simulation.Credits >= 160;
    [RelayCommand( CanExecute = nameof(CanLaunch) )]
    void Launch( ) {
        if ( !CanLaunch( ) || !Simulation.Launch( ) ) return;
        var ship = new ShipViewModel( Simulation.Vessels[^1], Select ); Ships.Add( ship ); SelectedShip = ship;
        OnPropertyChanged( nameof(FleetCount) ); LaunchCommand.NotifyCanExecuteChanged( );
    }
    [RelayCommand]
    void Briefing( ) => BriefingVisibility = N.Visibility.Visible;
    [RelayCommand]
    void Dismiss( ) => BriefingVisibility = N.Visibility.Collapsed;
    [RelayCommand]
    void Fullscreen( ) => ToggleFullscreen?.Invoke( );

    private void Select( ShipViewModel ship ) => SelectedShip = ship;
    public void AddEvent( string text ) {
        Events.Insert( 0, new( ) { Time = TimeSpan.FromSeconds( Simulation.Time ).ToString( @"mm\:ss" ), Message = text } );
        while ( Events.Count > 5 ) Events.RemoveAt( Events.Count - 1 );
    }
    public void Tick( double dt, float width, float height, float scale ) {
        var previousTarget = Camera.Target;
        Simulation.Tick( dt );
        if ( FollowSelection ) {
            Camera.Target = SelectedShip.Vessel.Position;
            float turn = MathF.Atan2( Camera.Target.X, Camera.Target.Z ) - MathF.Atan2( previousTarget.X, previousTarget.Z );
            Camera.Yaw += MathF.IEEERemainder( turn, MathF.Tau );
        }
        if ( AutoCamera ) Camera.Yaw += (float)dt * 0.055f;
        _notifyTime += dt;
        LayoutLabels( width, height, scale );
        if ( _notifyTime < 0.1 ) return;
        _notifyTime = 0;
        foreach ( var ship in Ships ) ship.Refresh( );
        OnPropertyChanged( nameof(Credits) ); OnPropertyChanged( nameof(Research) ); OnPropertyChanged( nameof(Clock) );
        LaunchCommand.NotifyCanExecuteChanged( );
    }
    public void ReportFrame( double dt, uint batches ) {
        LastBatches = batches; _frames++; _statsTime += dt;
        if ( _statsTime < 0.5 ) return;
        Performance = $"{_frames / _statsTime:F0} FPS   ·   {1000 * _statsTime / _frames:F1} ms   ·   {batches} UI batches   ·   2 frames in flight";
        _statsTime = 0; _frames = 0;
    }
    private void LayoutLabels( float width, float height, float scale ) {
        var viewport = Camera.GetViewport( width, height );
        var occupied = new List<ScreenViewport>( );
        foreach ( var ship in Ships.OrderByDescending( item => ReferenceEquals( item, SelectedShip ) ) ) {
            bool visible = ShowLabels && Camera.Project( ship.Vessel.Position, width, height, out _ );
            Camera.Project( ship.Vessel.Position, width, height, out var anchor );
            float w = (ship.MarkerText.Length * 6.8f + 16) * scale, h = 24 * scale;
            ScreenViewport box = default;
            bool placed = false;
            foreach ( var offset in new System.Numerics.Vector2[] { new( 18, -12 ), new( 18, -40 ), new( 18, 16 ), new( -w / scale - 18, -12 ), new( 18, -68 ), new( 18, 44 ) } ) {
                float x = Math.Clamp( anchor.X + offset.X * scale, viewport.X + 8 * scale, Math.Max( viewport.X + 8 * scale, viewport.X + viewport.Width - w - 8 * scale ) );
                float y = Math.Clamp( anchor.Y + offset.Y * scale, viewport.Y + 88 * scale, Math.Max( viewport.Y + 88 * scale, viewport.Y + viewport.Height - h - 46 * scale ) );
                box = new( x, y, w, h );
                if ( occupied.Any( other => box.X < other.X + other.Width + 4 * scale && box.X + box.Width + 4 * scale > other.X && box.Y < other.Y + other.Height + 3 * scale && box.Y + box.Height + 3 * scale > other.Y ) ) continue;
                placed = true; break;
            }
            visible &= placed;
            if ( visible ) occupied.Add( box );
            ship.PlaceLabel( anchor, box, scale, visible );
        }
    }
    public bool SelectAt( float x, float y, float width, float height ) {
        foreach ( var ship in Ships ) {
            if ( ship.MarkerVisibility == N.Visibility.Visible && ship.LabelBounds.Contains( x, y ) ) { SelectedShip = ship; return true; }
        }
        float best = 40 * 40;
        ShipViewModel? picked = null;
        foreach ( var ship in Ships ) {
            if ( !Camera.Project( ship.Vessel.Position, width, height, out var pixel ) ) continue;
            float distance = System.Numerics.Vector2.DistanceSquared( pixel, new( x, y ) );
            if ( distance >= best ) continue;
            best = distance; picked = ship;
        }
        if ( picked is null ) return false;
        SelectedShip = picked; return true;
    }
}
