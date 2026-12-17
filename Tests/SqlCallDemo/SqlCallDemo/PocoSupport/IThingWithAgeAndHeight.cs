namespace SqlCallDemo.PocoSupport;

public partial interface IThingWithAgeAndHeight : IThing
{
    int Age { get; set; }

    int Height { get; set; }
}
