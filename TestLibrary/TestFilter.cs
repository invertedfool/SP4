using System;
using System.Reflection;

namespace TestLibrary
{

    public class TestFilter
    {
        public delegate bool FilterDelegate(MethodInfo method, TestMethodAttribute attr);

        public static FilterDelegate ByCategory(string category)
        {
            return (method, attr) => attr.Category == category;
        }

        public static FilterDelegate ByPriority(int minPriority, int maxPriority)
        {
            return (method, attr) => attr.Priority >= minPriority && attr.Priority <= maxPriority;
        }

        public static FilterDelegate ByAuthor(string author)
        {
            return (method, attr) => attr.Author == author;
        }

        public static FilterDelegate And(params FilterDelegate[] filters)
        {
            return (method, attr) =>
            {
                foreach (var filter in filters)
                {
                    if (!filter(method, attr))
                        return false;
                }
                return true;
            };
        }

        public static FilterDelegate Or(params FilterDelegate[] filters)
        {
            return (method, attr) =>
            {
                foreach (var filter in filters)
                {
                    if (filter(method, attr))
                        return true;
                }
                return false;
            };
        }

        public static FilterDelegate Not(FilterDelegate filter)
        {
            return (method, attr) => !filter(method, attr);
        }

        public static FilterDelegate All()
        {
            return (method, attr) => true;
        }
    }
}
