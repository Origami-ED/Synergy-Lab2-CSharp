using Microsoft.EntityFrameworkCore;

namespace Lab2_Part2
{
    public class Author
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class Book
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int AuthorId { get; set; }
        public Author Author { get; set; } = null!;
        public decimal Price { get; set; }
    }

    public class AppDbContext : DbContext
    {
        public DbSet<Book> Books => Set<Book>();
        public DbSet<Author> Authors => Set<Author>();

        protected override void OnConfiguring(DbContextOptionsBuilder options)
        {
            options.UseSqlite(Environment.GetEnvironmentVariable("LAB2_LIBRARY_DB")
                ?? "Data Source=library-v2.db");
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            builder.Entity<Author>().Property(a => a.Name).IsRequired();
            builder.Entity<Book>().Property(b => b.Title).IsRequired();
            builder.Entity<Book>().HasOne(b => b.Author).WithMany()
                .HasForeignKey(b => b.AuthorId).OnDelete(DeleteBehavior.Restrict);
        }
    }

    public interface IRepository<T> where T : class
    {
        T? GetById(int id);
        IEnumerable<T> GetAll();
        void Add(T entity);
        void Update(T entity);
        void Delete(int id);
        Task<T?> GetByIdAsync(int id);
        Task<IEnumerable<T>> GetAllAsync();
        Task AddAsync(T entity);
        Task DeleteAsync(int id);
    }

    public class EfRepository<T> : IRepository<T> where T : class
    {
        protected readonly AppDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public EfRepository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public T? GetById(int id) => _dbSet.Find(id);
        public IEnumerable<T> GetAll() => _dbSet.ToList();
        public void Add(T entity) => _dbSet.Add(entity);
        public void Update(T entity) => _dbSet.Update(entity);
        public void Delete(int id)
        {
            var entity = GetById(id);
            if (entity != null) _dbSet.Remove(entity);
        }

        public async Task<T?> GetByIdAsync(int id) => await _dbSet.FindAsync(id);
        public async Task<IEnumerable<T>> GetAllAsync() => await _dbSet.ToListAsync();

        public async Task AddAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await GetByIdAsync(id);
            if (entity != null) _dbSet.Remove(entity);
        }
    }

    public interface IBookRepository : IRepository<Book>
    {
        Task<IEnumerable<Book>> GetBooksByAuthorAsync(string author);
    }

    public class BookRepository : EfRepository<Book>, IBookRepository
    {
        public BookRepository(AppDbContext context) : base(context) { }

        public async Task<IEnumerable<Book>> GetBooksByAuthorAsync(string author)
        {
            return await _context.Books.Include(b => b.Author)
                .Where(b => b.Author.Name.Contains(author)).ToListAsync();
        }
    }

    // Оба репозитория используют один контекст и сохраняют изменения вместе.
    public class UnitOfWork
    {
        private readonly AppDbContext _context;
        public IRepository<Author> Authors { get; }
        public IBookRepository Books { get; }

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
            Authors = new EfRepository<Author>(context);
            Books = new BookRepository(context);
        }

        public Task<int> SaveChangesAsync() => _context.SaveChangesAsync();
    }

    class Program
    {
        static async Task Main()
        {
            using var context = new AppDbContext();
            await context.Database.EnsureCreatedAsync();
            var unit = new UnitOfWork(context);
            var tolstoy = new Author { Name = "Толстой" };
            var dostoevsky = new Author { Name = "Достоевский" };
            var first = new Book { Title = "Война и мир", Author = tolstoy, Price = 1500 };
            var second = new Book { Title = "Преступление и наказание", Author = dostoevsky, Price = 1200 };

            await unit.Authors.AddAsync(tolstoy);
            await unit.Authors.AddAsync(dostoevsky);
            await unit.Books.AddAsync(first);
            await unit.Books.AddAsync(second);
            int saved = await unit.SaveChangesAsync();
            Console.WriteLine($"CREATE: добавлены авторы и книги; Unit of Work сохранил {saved} записи.");
            Console.WriteLine($"ID книг: {first.Id}, {second.Id}");

            context.ChangeTracker.Clear();
            Console.WriteLine("\nREAD: все книги:");
            foreach (var book in await unit.Books.GetAllAsync())
                Console.WriteLine($"- {book.Id}: {book.Title} - {book.Price} руб.");

            var found = await unit.Books.GetByIdAsync(first.Id)
                ?? throw new InvalidOperationException("Книга не найдена");
            Console.WriteLine($"READ по ID {found.Id}: {found.Title}");

            Console.WriteLine("\nПоиск по автору Толстой:");
            foreach (var book in await unit.Books.GetBooksByAuthorAsync("Толстой"))
                Console.WriteLine($"- {book.Title} ({book.Author.Name})");

            found.Price = 1750;
            unit.Books.Update(found);
            await unit.SaveChangesAsync();
            context.ChangeTracker.Clear();
            var updated = await unit.Books.GetByIdAsync(first.Id);
            if (updated?.Price != 1750) throw new InvalidOperationException("UPDATE не выполнен");
            Console.WriteLine($"\nUPDATE: ID {first.Id}, новая цена {updated.Price} руб.");

            await unit.Books.DeleteAsync(first.Id);
            await unit.SaveChangesAsync();
            context.ChangeTracker.Clear();
            if (await unit.Books.GetByIdAsync(first.Id) != null)
                throw new InvalidOperationException("DELETE не выполнен");
            Console.WriteLine($"DELETE: книга ID {first.Id} удалена.");
            Console.WriteLine("\nОставшиеся книги:");
            foreach (var book in await unit.Books.GetAllAsync())
                Console.WriteLine($"- {book.Id}: {book.Title}");
        }
    }
}
