using System;

namespace HomeLabsOne.Unified.Drivers.Motion
{
	public sealed partial class Tmc5160 : IDisposable
	{
		private bool disposed;

		public Tmc5160()
		{
		}
		
		/// <summary>
		/// Releases the resources used by the device.
		/// </summary>
		/// <remarks>Subsequent calls have no effect.</remarks>
		public void Dispose()
		{
			if( this.disposed )
			{
				return;
			}

			this.disposed = true;
		}
	}
}
