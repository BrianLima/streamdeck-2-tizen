namespace StreamDeck2Tizen.Core.Remote;

public sealed class TvUnreachableException(Exception? innerException = null)
    : Exception("The TV did not answer or dropped the connection.", innerException);
