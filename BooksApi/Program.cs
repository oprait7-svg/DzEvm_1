using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(o =>
    o.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(allowIntegerValues: false)));

builder.Services.AddSingleton<IBookService, BookService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();


[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class BooksController : ControllerBase
{
    private readonly IBookService _bookService;

    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    [HttpGet]
    public ActionResult<PageResponse> GetPage(int page = 1, int size = 10)
    {
        if (page < 1 || size < 1 || size > 50)
            return BadRequest("page от 1, size от 1 до 50");

        var all = _bookService.GetAll();
        var items = all.Skip((page - 1) * size)
            .Take(size)
            .Select(ToResponse)
            .ToList();

        return new PageResponse(items, page, size, all.Count);
    }

    [HttpGet("{id:int}")]
    public ActionResult<BookResponse> GetById(int id)
    {
        var book = _bookService.GetById(id);

        if (book is null)
            return NotFound();

        return ToResponse(book);
    }

    [HttpPost]
    public ActionResult<BookResponse> Create(CreateBookRequest request)
    {
        var book = _bookService.Add(request);

        if (book is null)
            return Conflict($"уже есть: {request.Title}");

        return CreatedAtAction(
            nameof(GetById),
            new { id = book.Id },
            ToResponse(book));
    }

    [HttpPut("{id:int}")]
    public ActionResult<BookResponse> Update(int id, CreateBookRequest request)
    {
        var book = _bookService.Update(id, request);

        if (book is null)
            return NotFound();

        return ToResponse(book);
    }

    [HttpPatch("{id:int}")]
    public ActionResult<BookResponse> Patch(int id, PatchBookRequest request)
    {
        var book = _bookService.Patch(id, request);

        if (book is null)
            return NotFound();

        return ToResponse(book);
    }

    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        if (!_bookService.Delete(id))
            return NotFound();

        return NoContent();
    }

    [HttpGet("boom")]
    public IActionResult Boom()
    {
        
        throw new InvalidOperationException("Тестовая ошибка");
    }

    private static BookResponse ToResponse(Book b) =>
        new(b.Id, b.Title, b.Published, b.Genre);
}


public interface IBookService
{
    List<Book> GetAll();
    Book? GetById(int id);
    Book? Add(CreateBookRequest request);
    Book? Update(int id, CreateBookRequest request);
    Book? Patch(int id, PatchBookRequest request);
    bool Delete(int id);
}


public class BookService : IBookService
{
    private readonly List<Book> _books =
    [
        new(1, "Война и мир", new DateOnly(1869, 12, 1), Genre.Novel, "взять у Маши"),
        new(2, "Идиот", new DateOnly(1869, 12, 1), Genre.Novel, "закупка 450 ₽"),
        new(3, "Дубровский", new DateOnly(1841, 1, 1), Genre.Novel, "на списание"),
        new(4, "Бородино", new DateOnly(1837, 1, 1), Genre.Poem, "подарок"),
        new(5, "Шинель", new DateOnly(1842, 1, 1), Genre.Story, "закупка 120 ₽"),
    ];

    private int _lastId = 5;

    public List<Book> GetAll() => _books;

    public Book? GetById(int id) =>
        _books.FirstOrDefault(b => b.Id == id);

    public Book? Add(CreateBookRequest request)
    {
        if (_books.Any(b => b.Title == request.Title))
            return null;

        var book = new Book(
            ++_lastId,
            request.Title,
            request.Published!.Value,
            request.Genre!.Value,
            "только для своих");

        _books.Add(book);
        return book;
    }

    public Book? Update(int id, CreateBookRequest request)
    {
        int index = _books.FindIndex(b => b.Id == id);

        if (index < 0)
            return null;

        _books[index] = _books[index] with
        {
            Title = request.Title,
            Published = request.Published!.Value,
            Genre = request.Genre!.Value
        };

        return _books[index];
    }

    public Book? Patch(int id, PatchBookRequest request)
    {
        int index = _books.FindIndex(b => b.Id == id);

        if (index < 0)
            return null;

        var old = _books[index];

        _books[index] = old with
        {
            Title = request.Title ?? old.Title,
            Published = request.Published ?? old.Published,
            Genre = request.Genre ?? old.Genre
        };

        return _books[index];
    }

    public bool Delete(int id) =>
        _books.RemoveAll(b => b.Id == id) > 0;
}


public enum Genre
{
    Novel,
    Poem,
    Story
}


public record Book(
    int Id,
    string Title,
    DateOnly Published,
    Genre Genre,
    string InternalNote);



public record CreateBookRequest(
    // ЗАДАЧА 1: название обязательно, не пустое и не из одних пробелов
    [Required]
    // ЗАДАЧА 2: длина названия от 2 до 100 символов
    [MinLength(2)]
    [MaxLength(100)]
    string Title,

    // ЗАДАЧА 3: обязательная дата с nullable-типом
    [Required]
    DateOnly? Published,

    // ЗАДАЧА 4: обязательный жанр с nullable-типом
    [Required]
    Genre? Genre
);



public record PatchBookRequest(
    string? Title = null,
    DateOnly? Published = null,
    Genre? Genre = null
);



public record BookResponse(
    int Id,
    string Title,
    DateOnly Published,
    Genre Genre
);



public record PageResponse(
    List<BookResponse> Items,
    int Page,
    int Size,
    int Total
);
