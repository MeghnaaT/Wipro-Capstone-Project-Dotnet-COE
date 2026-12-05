namespace XYZEvents.Application.Interfaces;

public interface IBookingLockProvider
{
    Task<IDisposable> AcquireEventLockAsync(Guid eventId, CancellationToken cancellationToken = default);
}
