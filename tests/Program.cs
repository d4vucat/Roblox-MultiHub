using System;

namespace RobloxMultiHub.Tests
{
    // Runs every test. The exit code is the number of failures, so CI turns red when one fails.
    static class TestMain
    {
        static int Main()
        {
            try
            {
                ResolveTests.Run();
                ScanTests.Run();
                UpdaterTests.Run();
                PortableTests.Run();
                FeatureTests.Run();
            }
            catch (Exception ex)
            {
                T.Failed++;
                Console.WriteLine("FAIL a test crashed: " + ex);
            }
            Console.WriteLine();
            Console.WriteLine(T.Passed + " passed, " + T.Failed + " failed, " + T.Skipped + " skipped");
            return T.Failed;
        }
    }
}
