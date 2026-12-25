using System;

namespace TheNorth.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public sealed class TaskInfoAttribute : Attribute
    {
        public string Name { get; set; }
        public string MenuName { get; set; }
    }
}