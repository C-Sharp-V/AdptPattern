namespace CSharpV.Adpt.Pattern.Test;

using System;

internal sealed class CallbackException : Exception
{
    public CallbackException()
    {
    }

    public CallbackException(string message)
        : base(message)
    {
    }

    public CallbackException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
