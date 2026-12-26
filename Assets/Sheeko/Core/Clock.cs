using System;

namespace Sheeko.Core
{
    public interface IClock
    {
        /// <summary>Whole days since 1 January 2000 in the device's own time zone.</summary>
        int Today { get; }
    }

    public sealed class DeviceClock : IClock
    {
        static readonly DateTime Start = new DateTime(2000, 1, 1);
        public int Today => (DateTime.Now.Date - Start).Days;
    }
}
