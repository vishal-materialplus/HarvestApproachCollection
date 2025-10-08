using System;

namespace CycleTLS.Interfaces
{
    public interface ICycleServer : IDisposable
    {
        bool Start();
    }
}
