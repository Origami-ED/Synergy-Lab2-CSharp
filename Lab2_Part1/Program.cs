using System;
using System.Collections.Generic;

namespace Lab2_Part1
{
    public interface IMovable { void Move(int x, int y); }
    public class Point : IMovable
    {
        public int X { get; set; }
        public int Y { get; set; }
        public void Move(int x, int y)
        {
            X += x; Y += y;
            Console.WriteLine($"Точка перемещена в координаты: X={X}, Y={Y}");
        }
    }

    public interface IDrawable { void Draw(); }

    public interface IShape
    {
        double GetArea();
        double GetPerimeter();
    }
    public class Circle : IShape, IDrawable
    {
        public double Radius { get; set; } = 5;
        public void Draw() => Console.WriteLine("Рисуется круг (Circle)");
        public double GetArea() => Math.PI * Radius * Radius;
        public double GetPerimeter() => 2 * Math.PI * Radius;
    }
    public class Rectangle : IShape, IDrawable
    {
        public double Width { get; set; } = 4;
        public void Draw() => Console.WriteLine("Рисуется прямоугольник (Rectangle)");
        public double Height { get; set; } = 6;
        public double GetArea() => Width * Height;
        public double GetPerimeter() => 2 * (Width + Height);
    }
    public interface I3DShape : IShape { double GetVolume(); }
    public class Cube : I3DShape
    {
        public double Side { get; set; } = 3;
        public double GetArea() => 6 * Side * Side;
        public double GetPerimeter() => 12 * Side;
        public double GetVolume() => Side * Side * Side;
    }

    // Исходный вариант до разделения интерфейса (ISP).
    namespace BeforeIsp
    {
        public interface IDevice
        {
            void Print();
            void Scan();
            void Fax();
        }

        public class Printer : IDevice
        {
            public void Print() => Console.WriteLine("Принтер печатает...");
            public void Scan() { }
            public void Fax() { }
        }

        public class Scanner : IDevice
        {
            public void Print() { }
            public void Scan() => Console.WriteLine("Сканер сканирует...");
            public void Fax() { }
        }
    }

    public interface IPrinter { void Print(); }
    public interface IScanner { void Scan(); }
    public interface IFax { void Fax(); }
    public class Printer : IPrinter { public void Print() => Console.WriteLine("Принтер печатает..."); }
    public class Scanner : IScanner { public void Scan() => Console.WriteLine("Сканер сканирует..."); }
    public class MultifunctionDevice : IPrinter, IScanner, IFax
    {
        public void Print() => Console.WriteLine("МФУ печатает...");
        public void Scan() => Console.WriteLine("МФУ сканирует...");
        public void Fax() => Console.WriteLine("МФУ отправляет факс...");
    }

    public interface IPayable { void Pay(decimal amount); }
    public class CreditCard : IPayable { public void Pay(decimal amount) => Console.WriteLine($"Оплачено картой: {amount} руб."); }
    public class Cash : IPayable { public void Pay(decimal amount) => Console.WriteLine($"Оплачено наличными: {amount} руб."); }

    public interface ILogger { void Log(string message); }
    public class ConsoleLogger : ILogger { public void Log(string message) => Console.WriteLine($"[Консоль] {message}"); }
    public class FileLogger : ILogger
    {
        private readonly string _path;
        public FileLogger(string path) => _path = path;
        public void Log(string message) => File.AppendAllText(_path, message + Environment.NewLine);
    }

    class Program
    {
        static void ProcessPayment(IPayable method, decimal amount) => method.Pay(amount);
        static void DoWork(ILogger logger) => logger.Log("Выполнение какой-то работы...");
        static void DrawShapes(List<IDrawable> shapes)
        {
            foreach (var shape in shapes) shape.Draw();
        }

        static void PrintShapeInfo(IShape shape) => Console.WriteLine($"Площадь: {shape.GetArea():F2}, Периметр: {shape.GetPerimeter():F2}");

        static void Main(string[] args)
        {
            Console.WriteLine("--- Задание 1 ---");
            Point p = new Point();
            p.Move(10, 20);
            List<IDrawable> shapes = new List<IDrawable> { new Circle(), new Rectangle() };
            DrawShapes(shapes);

            Console.WriteLine("\n--- Задание 2 ---");
            PrintShapeInfo(new Circle());
            PrintShapeInfo(new Rectangle());
            Cube cube = new Cube();
            Console.WriteLine($"Объем куба: {cube.GetVolume()}");

            Console.WriteLine("\n--- Задание 3 ---");
            Console.WriteLine("До разделения IDevice:");
            BeforeIsp.IDevice oldPrinter = new BeforeIsp.Printer();
            BeforeIsp.IDevice oldScanner = new BeforeIsp.Scanner();
            oldPrinter.Print();
            oldScanner.Scan();
            oldPrinter.Scan(); // Пустой метод, который принтеру не нужен.
            Console.WriteLine("После разделения:");
            IPrinter printer = new Printer();
            IScanner scanner = new Scanner();
            printer.Print();
            scanner.Scan();
            MultifunctionDevice mfd = new MultifunctionDevice();
            mfd.Print(); mfd.Scan(); mfd.Fax();

            Console.WriteLine("\n--- Задание 4 ---");
            ProcessPayment(new CreditCard(), 1500);
            ProcessPayment(new Cash(), 500);
            DoWork(new ConsoleLogger());
            string logPath = Environment.GetEnvironmentVariable("LAB2_LOG") ?? "lab2.log";
            DoWork(new FileLogger(logPath));
            Console.WriteLine($"Запись в файле: {File.ReadLines(logPath).Last()}");
            Console.WriteLine($"Файл: {Path.GetFullPath(logPath)}");
        }
    }
}