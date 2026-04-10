using System.Collections.Generic;
using TestLibrary;
using TestedProject;

namespace TestProject
{
    [TestClass]
    public class GeneratedTests
    {
        private Calculator _calc;

        [Setup]
        public void Setup() => _calc = new Calculator();

        // Параметризованные тесты с использованием yield return
        
        [TestMethod(Category = "Generated", Author = "System")]
        public void Test_Addition_Generated()
        {
            // Используем генератор для создания тестовых случаев
            foreach (var testCase in TestDataGenerator.GeneratePairs(5))
            {
                int a = (int)testCase[0];
                int b = (int)testCase[1];
                int expected = (int)testCase[2];
                
                Assert.AreEqual(expected, _calc.Add(a, b));
            }
        }

        [TestMethod(Category = "Generated", Author = "System")]
        public void Test_Division_Generated()
        {
            // Используем генератор для деления
            foreach (var testCase in TestDataGenerator.GenerateDivisionCases())
            {
                double a = (double)testCase[0];
                double b = (double)testCase[1];
                double expected = (double)testCase[2];
                
                Assert.AreEqual(expected, _calc.Divide(a, b));
            }
        }

        [TestMethod(Category = "Generated", Author = "System", Priority = 2)]
        public void Test_Primes_Generated()
        {
            // Проверяем простые числа через генератор
            foreach (var testCase in TestDataGenerator.GeneratePrimes(20))
            {
                int number = (int)testCase[0];
                bool expected = (bool)testCase[1];
                
                Assert.AreEqual(expected, _calc.IsPrime(number));
            }
        }

        [TestMethod(Category = "Generated", Author = "System")]
        public void Test_Average_Generated()
        {
            // Тестируем среднее значение через генератор
            foreach (var testCase in TestDataGenerator.GenerateArrays())
            {
                int[] array = (int[])testCase[0];
                double expected = (double)testCase[1];
                
                Assert.AreEqual(expected, _calc.Average(array));
            }
        }
    }
}
