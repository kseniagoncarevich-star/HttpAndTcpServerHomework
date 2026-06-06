using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

public class Program
{
    private static readonly HttpClient httpClient = new HttpClient { BaseAddress = new Uri("https://localhost:7167") };

    public static async Task Main(string[] args)
    {
        await GetAllBooks();
        await GetBookById(1);
        await UpdateBook();
        await CreateBook();
        await GetAllBooks();
        await DeleteBook(1);

        Console.WriteLine();
        await GetAllBooks();

        Console.ReadLine();
    }

    static async Task GetAllBooks()
    {
        try
        {
            var response = await httpClient.GetAsync("/book");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var books = JsonSerializer.Deserialize<List<Book>>(content, options);

            if (books != null)
            {
                foreach (var book in books)
                {
                    Console.WriteLine($"Id: {book.Id}, Title: {book.Title}, Author: {book.Author}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при получении списка книг: {ex.Message}");
        }
    }

    static async Task GetBookById(int id)
    {
        try
        {
            var response = await httpClient.GetAsync($"/book/{id}");
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            var book = JsonSerializer.Deserialize<Book>(content, options);

            if (book != null)
            {
                Console.WriteLine($"Id: {book.Id}, Title: {book.Title}, Author: {book.Author}");
            }
            else
            {
                Console.WriteLine($"Книга с ID={id} не найдена");
            }
        }
        catch (HttpRequestException)
        {
            Console.WriteLine($"Книга с ID={id} не найдена или произошла ошибка при запросе");
        }
    }

    static async Task CreateBook()
    {
        Console.WriteLine("Введите название книги:");
        var title = Console.ReadLine();
        Console.WriteLine("Введите автора:");
        var author = Console.ReadLine();

        var newBook = new Book
        {
            Title = title,
            Author = author
        };

        try
        {
            var response = await httpClient.PostAsJsonAsync("/book", newBook);
            response.EnsureSuccessStatusCode();
            Console.WriteLine("Книга успешно добавлена");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при добавлении книги: {ex.Message}");
        }
    }

    static async Task UpdateBook()
    {
        Console.WriteLine("Введите ID книги для обновления:");
        if (!int.TryParse(Console.ReadLine(), out int id))
        {
            Console.WriteLine("Некорректный ID");
            return;
        }

        Console.WriteLine("Введите новое название книги:");
        var title = Console.ReadLine();
        Console.WriteLine("Введите нового автора:");
        var author = Console.ReadLine();

        var updatedBook = new Book
        {
            Id = id,
            Title = title,
            Author = author
        };

        try
        {
            var response = await httpClient.PutAsJsonAsync($"/book/{id}", updatedBook);
            response.EnsureSuccessStatusCode();
            Console.WriteLine("Книга обновлена");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при обновлении книги: {ex.Message}");
        }
    }

    static async Task DeleteBook(int id)
    {
        try
        {
            var response = await httpClient.DeleteAsync($"/book/{id}");
            response.EnsureSuccessStatusCode();
            Console.WriteLine($"Книга с ID={id} удалена");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка при удалении книги: {ex.Message}");
        }
    }
}