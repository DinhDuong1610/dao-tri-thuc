using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace DaoTriThuc.Domain.Content
{
    internal static class ContentLists
    {
        /// <summary>Defensive read-only copy so callers cannot mutate a model after construction.</summary>
        public static IReadOnlyList<T> Copy<T>(IEnumerable<T> source, string paramName)
        {
            if (source == null)
            {
                throw new ArgumentNullException(paramName);
            }

            var list = new List<T>(source);
            foreach (T item in list)
            {
                if (item == null)
                {
                    throw new ArgumentException("List items must not be null.", paramName);
                }
            }

            return new ReadOnlyCollection<T>(list);
        }
    }
}
