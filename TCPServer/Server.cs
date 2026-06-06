using Core;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using TcpServer.Repositories;

namespace TcpServer;

public class Server : IDisposable
{
    private readonly Socket _serverSocket;
    private Socket? _clientSocket;

    private const int BufferSize = 1024;

    public Server(EndPoint endPoint, int backlog)
    {
        _serverSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);

        _serverSocket.Bind(endPoint);
        _serverSocket.Listen(backlog);
    }

    public async Task RunAsync()
    {
        while (true)
        {
            await ReceiveAsync();
        }
    }

    public async Task ReceiveAsync()
    {
        _clientSocket = await _serverSocket.AcceptAsync();
        var requestDto = await ReadResponceAsync(_clientSocket);

        switch (requestDto.Operation)
        {
            case DictionaryOperation.Create:
                await HandleCreateAsync(requestDto);
                break;
            case DictionaryOperation.Read:
                await HandleReadAsync(_clientSocket);
                break;
            case DictionaryOperation.Update:
                await HandleUpdateAsync(_clientSocket, requestDto);
                break;
            case DictionaryOperation.Delete:
                await HandleDeleteAsync(requestDto);
                break;
        }
    }

    private static async Task<(DictionaryResponce, string)> HandleCreateAsync(RequestDto requestDto)
    {
        if (string.IsNullOrWhiteSpace(requestDto.Body))
        {
            return (DictionaryResponce.BadRequest, "Запрос пустой");
        }

        var book = JsonSerializer.Deserialize<Book>(requestDto.Body);
        if (book == null)
        {
            return (DictionaryResponce.BadRequest, "Некорректный формат книги");
        }

        var bookRepository = new BookRepository();
        await bookRepository.AddAsync(book);

        return (DictionaryResponce.OK, "Книга добавлена");
    }

    private static async Task<(DictionaryResponce, string)> HandleReadAsync(Socket clientSocket)
    {
        var bookRepository = new BookRepository();
        var books = await bookRepository.GetAllAsync();

        if (books == null || books.Count == 0)
        return (DictionaryResponce.NotFoundResource, "Нет данных");

        var serializeBooks = JsonSerializer.Serialize(books);

        return (DictionaryResponce.OK, serializeBooks);
    }

    private static async Task<(DictionaryResponce, string)> HandleUpdateAsync(Socket clientSocket, RequestDto requestDto)
    {
        if (string.IsNullOrWhiteSpace(requestDto.Body))
        return (DictionaryResponce.BadRequest, "Пустой запрос");

        Book? book = null;
        try
        {
            book = JsonSerializer.Deserialize<Book>(requestDto.Body);

        }
        catch (Exception)
        {
        return (DictionaryResponce.BadRequest, "Некорректный формат книги");
        }
        if (book == null)
        return (DictionaryResponce.BadRequest, "Некорректная книга");

        var repository = new BookRepository();
        var existing = await repository.GetByIdAsync(book.Id);
        if (existing == null)
        return (DictionaryResponce.NotFoundResource, "Книга не найдена");

        await repository.UpdateAsync(book);
        return (DictionaryResponce.OK, "Книга обновлена");

    }

    private static async Task<(DictionaryResponce, string)> HandleDeleteAsync(RequestDto requestDto)
    {
        if (string.IsNullOrWhiteSpace(requestDto.Body))
        return (DictionaryResponce.BadRequest, "Пустое тело запроса");

        int id;
        try
        {
            id = JsonSerializer.Deserialize<int>(requestDto.Body);
        }
        catch
        {
            return (DictionaryResponce.BadRequest, "Некорректный формат id");
        }

        var repository = new BookRepository();
        var existing = await repository.GetByIdAsync(id);
        if (existing == null)
        return (DictionaryResponce.NotFoundResource, "Книга не найдена");

        await repository.RemoveAsync(id);
        return (DictionaryResponce.OK, "Книга удалена");
    }

    private static async Task<RequestDto> ReadResponceAsync(Socket clientSocket)
    {
        int readBytes;
        var buffer = new byte[BufferSize];
        var requestBuilder = new StringBuilder();
        do
        {
            readBytes = await clientSocket.ReceiveAsync(buffer);
            var request = Encoding.UTF8.GetString(buffer, 0, readBytes);
            requestBuilder.Append(request);
        }
        while (readBytes > 0);

        var requestString = requestBuilder.ToString();
        var requestDto = JsonSerializer.Deserialize<RequestDto>(requestString);

        return requestDto;
    }

    public static async Task SendAsync(Socket clientSocket, string responce)
    {
        var responceBytes = Encoding.UTF8.GetBytes(responce);
        await clientSocket.SendAsync(responceBytes);

        clientSocket.Shutdown(SocketShutdown.Send);

        clientSocket.Dispose();
    }

    public void Dispose()
    {
        _serverSocket.Dispose();
    }
}