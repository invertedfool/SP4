using System;

namespace TestLibrary
{
    // Атрибуты БЕЗ свойств
    [AttributeUsage(AttributeTargets.Class)]
    public class TestClassAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class SetupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class TeardownAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class ClassSetupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class ClassTeardownAttribute : Attribute { }

    // Атрибуты СО свойствами
    [AttributeUsage(AttributeTargets.Method)]
    public class TestMethodAttribute : Attribute
    {
        public int Priority { get; set; } = 100;
        public bool Skip { get; set; } = false;
        public string SkipReason { get; set; } = "";
        public string Description { get; set; } = "";
        public int TimeoutMs { get; set; } = 30000; // Таймаут теста
        public string Category { get; set; } = "";  // Категория для фильтрации
        public string Author { get; set; } = "";    // Автор для фильтрации
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class AsyncTestMethodAttribute : Attribute
    {
        public int Priority { get; set; } = 100;
        public bool Skip { get; set; } = false;
        public string SkipReason { get; set; } = "";
        public int TimeoutMs { get; set; } = 10000;
    }

    // Атрибут С параметрами
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestDataAttribute : Attribute
    {
        public object[] Parameters { get; set; }
        public TestDataAttribute(params object[] parameters)
        {
            Parameters = parameters;
        }
    }
}
