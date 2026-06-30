namespace NptLite.Gns.Exceptions;
public class AlreadyPaidException : Exception
{
    public AlreadyPaidException(string message) : base(message) { }
}
