using DXSharp.Graphics;

namespace DXSharp.Noesis;

/// <summary>Owns the independent command recordings for a scene and Noesis overlay on one direct queue.</summary>
/// <remarks>Use on the owning render thread. The queue must outlive this slot. Close both lists before submission.
/// A recording or submission failure is terminal for the current frame host; drain the queue before
/// destroying external renderer resources. The returned frame number describes both ordered submissions.</remarks>
public sealed class OverlayFrameSlot : IDisposable {
    readonly CommandQueue _queue;
    readonly CommandAllocator _sceneAllocator, _uiAllocator;
    ulong _fence;
    long _frame;
    bool _recording, _faulted, _disposed;

    public GraphicsCommandList SceneCommands { get; }
    public GraphicsCommandList UiCommands { get; }

    public OverlayFrameSlot( GraphicsDevice device, CommandQueue queue ) {
        ArgumentNullException.ThrowIfNull( device );
        ArgumentNullException.ThrowIfNull( queue );
        if ( queue.Kind != QueueKind.Direct ) throw new ArgumentException( "A direct queue is required.", nameof(queue) );
        _queue = queue;
        _sceneAllocator = device.CreateCommandAllocator( );
        try {
            _uiAllocator = device.CreateCommandAllocator( );
            try {
                SceneCommands = device.CreateCommandList( _sceneAllocator );
                try {
                    SceneCommands.Close( );
                    UiCommands = device.CreateCommandList( _uiAllocator );
                    try { UiCommands.Close( ); }
                    catch { UiCommands.Dispose( ); throw; }
                } catch { SceneCommands.Dispose( ); throw; }
            } catch { _uiAllocator.Dispose( ); throw; }
        } catch { _sceneAllocator.Dispose( ); throw; }
    }

    /// <summary>Waits for this slot's previous frame and opens both independent lists.</summary>
    /// <returns>The retired Noesis frame ID, or zero for a new slot.</returns>
    public long Begin( ) {
        EnsureUsable( );
        if ( _recording ) throw new InvalidOperationException( "Submit the current frame before beginning another." );
        try {
            if ( _fence != 0 ) _queue.Wait( _fence );
            _sceneAllocator.Reset( ); _uiAllocator.Reset( );
            SceneCommands.Reset( _sceneAllocator ); UiCommands.Reset( _uiAllocator );
            _recording = true;
            return _frame;
        } catch { _faulted = true; throw; }
    }

    /// <summary>Submits the closed scene list followed by the closed overlay list.</summary>
    public ulong Submit( long frame ) {
        EnsureUsable( );
        if ( !_recording ) throw new InvalidOperationException( "Begin a frame before submission." );
        if ( frame <= _frame ) throw new ArgumentOutOfRangeException( nameof(frame) );
        try {
            _fence = _queue.Submit( SceneCommands );
            _fence = _queue.Submit( UiCommands );
            _frame = frame;
            _recording = false;
            return _fence;
        } catch { _faulted = true; throw; }
    }

    void EnsureUsable( ) {
        ObjectDisposedException.ThrowIf( _disposed, this );
        if ( _faulted ) throw new InvalidOperationException( "The frame slot is faulted; recreate the host." );
    }

    public void Dispose( ) {
        if ( _disposed ) return;
        _disposed = true;
        try {
            if ( _faulted ) _queue.WaitIdle( );
            else if ( _fence != 0 ) _queue.Wait( _fence );
        } finally {
            UiCommands.Dispose( ); SceneCommands.Dispose( );
            _uiAllocator.Dispose( ); _sceneAllocator.Dispose( );
        }
    }
}
