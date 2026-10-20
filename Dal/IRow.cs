namespace Rdg.Dal;

public interface IRow
{
    int Id { get; }
    UnitOfWork? Uow { get; set; }

    void Insert();
    void Update();
    void Delete();
}
