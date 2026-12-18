namespace BeadyWork.Web.Storage;

public interface IObjectStore
{
    Task PutAsync(string key, byte[] content, string contentType, CancellationToken cancel);

    /// <summary>Returns null when there is no such object.</summary>
    Task<Stream?> GetAsync(string key, CancellationToken cancel);

    Task DeleteAsync(string key, CancellationToken cancel);
}

public class ObjectStoreException(Exception inner) : Exception("Object storage is unavailable.", inner);
