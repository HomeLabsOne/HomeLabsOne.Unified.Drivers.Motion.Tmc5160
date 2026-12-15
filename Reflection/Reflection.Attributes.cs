using System;

namespace HomeLabsOne.Reflection.Attributes
{
	/// <summary>
	/// Associates a class with a register address and name.
	/// </summary>
	/// <param name="address">The register address.</param>
	/// <param name="name">The register name.</param>
	[AttributeUsage( AttributeTargets.Class, Inherited = false )]
	public sealed class RegisterAttribute( byte address, string name ) : Attribute
	{
		public byte Address { get; } = address;

		public string Name { get; } = name;
	}

	/// <summary>
	/// Specifies the inclusive range of bits represented by a parameter.
	/// </summary>
	/// <remarks>The most significant and least significant bit indices must both be between 0 and 31, and the least
	/// significant bit must not exceed the most significant bit.</remarks>
	[AttributeUsage( AttributeTargets.Parameter, Inherited = false )]
	public sealed class BitsAttribute : Attribute
	{
		/// <summary>
		/// Initializes a bit range with the specified most-significant and least-significant bit positions.
		/// </summary>
		/// <param name="mostSignificantBit">The most-significant bit position, from 0 through 31.</param>
		/// <param name="leastSignificantBit">The least-significant bit position, from 0 through the most-significant bit.</param>
		/// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="mostSignificantBit" /> or <paramref name="leastSignificantBit" /> is outside the valid
		/// range, or <paramref name="leastSignificantBit" /> exceeds <paramref name="mostSignificantBit" />.</exception>
		public BitsAttribute( int mostSignificantBit, int leastSignificantBit )
		{
			if( mostSignificantBit is < 0 or > 31 )
			{
				throw new ArgumentOutOfRangeException( nameof( mostSignificantBit ) );
			}

			if( leastSignificantBit is < 0 or > 31 || leastSignificantBit > mostSignificantBit )
			{
				throw new ArgumentOutOfRangeException( nameof( leastSignificantBit ) );
			}

			this.MostSignificantBit = mostSignificantBit;
			this.LeastSignificantBit = leastSignificantBit;
		}

		/// <summary>
		/// Gets the number of bits from the least significant bit through the most significant bit.
		/// </summary>
		public int Width =>	MostSignificantBit - LeastSignificantBit + 1;

		/// <summary>
		/// Gets a mask spanning Width bits starting at LeastSignificantBit.
		/// </summary>
		public uint Mask =>
			Width == 32
				? uint.MaxValue
				: ( ( 1u << Width ) - 1 ) << LeastSignificantBit;

		/// <summary>
		/// Extracts the bits from the specified value.
		/// </summary>
		/// <param name="value">The value from which to extract the bits.</param>
		/// <returns>The extracted bits.</returns>
		public uint Extract( uint value ) => ( value & Mask ) >> LeastSignificantBit;

		/// <summary>
		/// Inserts a field value into a register value at the configured bit position.
		/// </summary>
		/// <param name="registerValue">The register value containing the field to replace.</param>
		/// <param name="fieldValue">The field value to insert into the register.</param>
		/// <returns>The register value with the field inserted.</returns>
		public uint Insert( uint registerValue, uint fieldValue )
				=> ( registerValue & ~Mask )
			   | ( ( fieldValue << LeastSignificantBit ) & Mask );

		/// <summary>
		/// Gets the position of the most significant set bit.
		/// </summary>
		public int MostSignificantBit { get; }

		/// <summary>
		/// Gets the least significant bit position.
		/// </summary>
		public int LeastSignificantBit { get; }
	}

	/// <summary>
	/// Specifies the minimum and maximum values for a parameter.
	/// </summary>
	/// <param name="minimum">The minimum value.</param>
	/// <param name="maximum">The maximum value.</param>
	[AttributeUsage( AttributeTargets.Parameter )]
	public sealed class RangeAttribute( double minimum, double maximum ) : Attribute
	{
		public double Minimum { get; } = minimum;

		public double Maximum { get; } = maximum;
	}

	/// <summary>
	/// Specifies the recommended range of values for a parameter.
	/// </summary>
	/// <remarks>Apply this attribute to parameters. It documents a recommended range but does not enforce
	/// it.</remarks>
	/// <param name="minimum">The minimum recommended value.</param>
	/// <param name="maximum">The maximum recommended value.</param>
	[AttributeUsage( AttributeTargets.Parameter )]
	public sealed class RecommendedRangeAttribute( double minimum, double maximum ) : Attribute
	{
		public double Minimum { get; } = minimum;

		public double Maximum { get; } = maximum;
	}

	/// <summary>
	/// Specifies the value to use when resetting a parameter.
	/// </summary>
	/// <param name="value">The value to use as the parameter's reset default.</param>
	[AttributeUsage( AttributeTargets.Parameter )]
	public sealed class ResetDefaultAttribute(	object value ) : Attribute
	{
		public object Value { get; } = value;
	}

	/// <summary>
	/// Specifies the unit of measurement.
	/// </summary>
	public enum UnitType
	{
		None,

		Nanoseconds,

		Microseconds,

		Milliseconds,

		Celsius,

		Volt,

		Ampere,

		Hertz,

		Rpm,

		Percent
	}

	/// <summary>
	/// Specifies the unit type associated with a parameter.
	/// </summary>
	/// <param name="unit">The unit type associated with the parameter.</param>
	[AttributeUsage( AttributeTargets.Parameter )]
	public sealed class UnitAttribute( UnitType unit ) : Attribute
	{
		public UnitType Unit { get; } = unit;
	}

	/// <summary>
	/// Specifies the permitted access mode.
	/// </summary>
	public enum AccessMode
	{
		Read,

		Write,

		ReadWrite
	}

	/// <summary>
	/// Specifies the access mode associated with a class.
	/// </summary>
	/// <remarks>This attribute is valid only on classes.</remarks>
	/// <param name="mode">The access mode to associate with the class.</param>
	[AttributeUsage( AttributeTargets.Class )]
	public sealed class AccessAttribute( AccessMode mode ) : Attribute
	{
		public AccessMode Mode { get; } = mode;
	}
}
