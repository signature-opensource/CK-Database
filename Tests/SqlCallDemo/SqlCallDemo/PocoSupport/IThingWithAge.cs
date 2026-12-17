namespace SqlCallDemo.PocoSupport;

public partial interface IThingWithAge : IThing
{
    int Age { get; set; }
}
