using Shapes.Commands;
using Shapes.Core.Listeners;
using Shapes.Gfx;

namespace ShapesApp;

public static class Program
{
    public static void Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Usage: Shapes <output.svg>");
            return;
        }

        string outputPath = args[0];

        (CommandDispatcher dispatcher, SvgCanvas canvas, List<Subscription> logSubscriptions) = Bootstrap.Create();

        try
        {
            while (Console.ReadLine() is { } line)
                dispatcher.Dispatch(line);

            canvas.Save(outputPath);
            Console.WriteLine($"Saved to {outputPath}");
        }
        finally
        {
            foreach (Subscription subscription in logSubscriptions)
                subscription.Dispose();
        }
    }
}
