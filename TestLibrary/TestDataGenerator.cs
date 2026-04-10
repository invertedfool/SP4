using System;
using System.Collections.Generic;

namespace TestLibrary
{

    public static class TestDataGenerator
    {

        public static IEnumerable<object[]> GenerateRange(int start, int end, int step = 1)
        {
            for (int i = start; i <= end; i += step)
            {
                yield return new object[] { i };
            }
        }


        public static IEnumerable<object[]> GeneratePairs(int count)
        {
            var random = new Random(42); 
            for (int i = 0; i < count; i++)
            {
                int a = random.Next(1, 100);
                int b = random.Next(1, 100);
                yield return new object[] { a, b, a + b };
            }
        }

        public static IEnumerable<object[]> GenerateDivisionCases()
        {
            yield return new object[] { 10.0, 2.0, 5.0 };
            yield return new object[] { 100.0, 4.0, 25.0 };
            yield return new object[] { 15.0, 3.0, 5.0 };
            yield return new object[] { 50.0, 10.0, 5.0 };
        }

        public static IEnumerable<object[]> GeneratePrimes(int maxNumber)
        {
            for (int n = 2; n <= maxNumber; n++)
            {
                bool isPrime = true;
                for (int i = 2; i <= Math.Sqrt(n); i++)
                {
                    if (n % i == 0)
                    {
                        isPrime = false;
                        break;
                    }
                }
                if (isPrime)
                {
                    yield return new object[] { n, true };
                }
            }
        }

        public static IEnumerable<object[]> GenerateArrays()
        {
            yield return new object[] { new[] { 1, 2, 3 }, 2.0 };
            yield return new object[] { new[] { 5, 10, 15 }, 10.0 };
            yield return new object[] { new[] { 1, 1, 1, 1 }, 1.0 };
            yield return new object[] { new[] { 10, 20, 30, 40, 50 }, 30.0 };
        }
    }
}
