namespace MgzNet;

/// <summary>Thrown when a recorded game cannot be parsed.</summary>
public class MgzParseException : Exception
{
    /// <summary>Byte position in the buffer or stream where parsing failed.</summary>
    public int Position { get; }

    public MgzParseException(string message, int position, Exception? inner = null)
        : base(message, inner)
    {
        Position = position;
    }
}
