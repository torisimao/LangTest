namespace LangTest
{
    public static partial class Program
    {
        static void Main()
        {
            var input = Console.ReadLine();
            var st = Stopwatch.StartNew();
            try
            {
                Console.WriteLine(Start(input));
            }
            catch (ArgumentException)
            {
                Console.WriteLine("トークン処理サイズが範囲を超えました");
            }
            st.Stop();
            Console.WriteLine($"{st.Elapsed}");
        }
    }
}
