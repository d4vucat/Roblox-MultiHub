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
                Updater.PublicKey = "";        // the tests publish unsigned releases; Beta3Tests uses a key of its own
                ResolveTests.Run();
                ScanTests.Run();
                UpdaterTests.Run();
                PortableTests.Run();
                FeatureTests.Run();
                Beta3Tests.Run();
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
