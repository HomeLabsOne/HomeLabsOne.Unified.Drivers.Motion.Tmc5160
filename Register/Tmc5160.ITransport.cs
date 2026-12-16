namespace HomeLabsOne.Unified.Drivers.Motion
{
	public interface ITransport
	{
		/// <summary>
		/// Reads a 32-bit value at the specified address.
		/// </summary>
		/// <param name="address">The address of the value to read.</param>
		/// <returns>The 32-bit value read at the specified address.</returns>
		uint ReadRegister( byte address );

		/// <summary>
		/// Writes a 32-bit value to the specified address.
		/// </summary>
		/// <param name="address">The address to write.</param>
		/// <param name="value">The 32-bit value to write.</param>
		void WriteRegister( byte address, uint value );
	}
}
