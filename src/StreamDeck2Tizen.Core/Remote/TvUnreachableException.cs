namespace StreamDeck2Tizen.Core.Remote;

public sealed class TvUnreachableException : Exception
{
    private const string NoConnection = "The TV did not answer or dropped the connection.";
    private const string NoAnswerAfterConnecting =
        "The TV connected but did not answer. It may be showing an Allow prompt; otherwise pair it again.";

    public TvUnreachableException(Exception? innerException = null)
        : this(NoConnection, innerException)
    {
    }

    private TvUnreachableException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }

    public static TvUnreachableException ConnectedButSilent(Exception timeout) => new(NoAnswerAfterConnecting, timeout);
}
