namespace Racer.Core;

public sealed partial class Car
{
    /// <summary>Independent wheel state for a parallel setup trial, copied at a physics boundary.</summary>
    public Car Fork()
    {
        var copy = (Car)MemberwiseClone();
        copy.WheelLoadN = (double[])WheelLoadN.Clone();
        copy.WheelOmega = (double[])WheelOmega.Clone();
        copy.WheelSpin = (double[])WheelSpin.Clone();
        copy.WheelSlip = (double[])WheelSlip.Clone();
        copy.WheelAbsT = (double[])WheelAbsT.Clone();
        return copy;
    }
}
