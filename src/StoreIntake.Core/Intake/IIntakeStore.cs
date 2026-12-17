namespace StoreIntake.Core.Intake;

public interface IIntakeStore
{
    T InTransaction<T>(Func<IIntakeSession, T> work);
}
