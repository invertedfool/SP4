using System.Threading;
using TestLibrary;
using TestedProject;

namespace TestProject
{
    [TestClass]
    public class ParametrizedTests
    {
        private Calculator _calc;

        [Setup]
        public void Setup() => _calc = new Calculator();

        // Тесты с категориями для фильтрации
        
        [TestMethod(Category = "Math", Author = "Alice", Priority = 1)]
        public void Test_Add_Simple()
        {
            Thread.Sleep(100);
            Assert.AreEqual(10, _calc.Add(7, 3));
        }

        [TestMethod(Category = "Math", Author = "Bob", Priority = 2)]
        public void Test_Multiply()
        {
            Thread.Sleep(120);
            Assert.AreEqual(50, _calc.Multiply(10, 5));
        }

        [TestMethod(Category = "Math", Author = "Alice", Priority = 1)]
        public void Test_Divide()
        {
            Thread.Sleep(200);
            Assert.AreEqual(5.0, _calc.Divide(25, 5));
        }

        [TestMethod(Category = "Advanced", Author = "Charlie", Priority = 3)]
        public void Test_Factorial()
        {
            Thread.Sleep(90);
            Assert.AreEqual(120, _calc.Factorial(5));
        }

        [TestMethod(Category = "Advanced", Author = "Charlie", Priority = 3)]
        public void Test_IsPrime()
        {
            Thread.Sleep(100);
            Assert.IsTrue(_calc.IsPrime(7));
        }

        [TestMethod(Category = "Stats", Author = "Bob", Priority = 2)]
        public void Test_Average()
        {
            Thread.Sleep(160);
            Assert.AreEqual(3.0, _calc.Average(new[] { 1, 2, 3, 4, 5 }));
        }

        [TestMethod(Category = "Math", Author = "Alice", Priority = 1)]
        public void Test_Subtract()
        {
            Thread.Sleep(150);
            Assert.AreEqual(2, _calc.Subtract(5, 3));
        }

        [TestMethod(Category = "Stats", Author = "Bob", Priority = 2)]
        public void Test_Average2()
        {
            Thread.Sleep(95);
            Assert.AreEqual(10.0, _calc.Average(new[] { 5, 10, 15 }));
        }

        [TestMethod(Category = "Advanced", Author = "Charlie", Priority = 3)]
        public void Test_Factorial2()
        {
            Thread.Sleep(130);
            Assert.AreEqual(24, _calc.Factorial(4));
        }

        [TestMethod(Category = "Math", Author = "Alice", Priority = 1)]
        public void Test_Add_Large()
        {
            Thread.Sleep(80);
            Assert.AreEqual(100, _calc.Add(60, 40));
        }
    }
}
