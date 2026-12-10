namespace ECommerce.Api.Repositories.Interfaces;

public interface IOrderTransaction : IAsyncDisposable
{
    Task CommitAsync();

    Task RollbackAsync();
}
