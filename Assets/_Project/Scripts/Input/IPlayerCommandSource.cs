// Anything that can provide PlayerCommands: the local keyboard/gamepad today,
// a network message from a client tomorrow.
public interface IPlayerCommandSource
{
    PlayerCommands Current { get; }
}
