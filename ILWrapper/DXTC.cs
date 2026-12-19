using System;
using ILWrapper.Enums;
using ILWrapper.Native;



namespace ILWrapper
{
	/// <summary>
	/// DevIL's DXT compression of raw pixels.
	/// </summary>
	public static class DXTC
	{
		// DevIL keeps the bound image in global state
		private static readonly object s_lock = new object();

		/// <summary>
		/// Compresses an image to DXT blocks.
		/// </summary>
		/// <param name="rgba">Pixels top row first, 4 bytes each: red, green, blue, alpha.</param>
		/// <param name="width">Width in pixels.</param>
		/// <param name="height">Height in pixels.</param>
		/// <param name="format"><see cref="CompressedDataFormat.DXT1"/>, <see cref="CompressedDataFormat.DXT1A"/>,
		/// <see cref="CompressedDataFormat.DXT3"/> or <see cref="CompressedDataFormat.DXT5"/>.</param>
		/// <returns>The DXT blocks, top row first.</returns>
		public static byte[] Compress(byte[] rgba, int width, int height, CompressedDataFormat format)
		{
			if (rgba is null) throw new ArgumentNullException(nameof(rgba));
			if (width <= 0 || height <= 0 || rgba.Length < width * height * 4) throw new ArgumentException("Pixels do not match the size given");

			// A new DevIL image starts with its bottom row, and DevIL flips it to compress it
			int stride = width * 4;
			var flipped = new byte[stride * height];
			for (int y = 0; y < height; ++y) Array.Copy(rgba, y * stride, flipped, (height - 1 - y) * stride, stride);
			rgba = flipped;

			lock (s_lock)
			{
				var id = IL.GenerateImage();

				try
				{
					IL.BindImage(id);

					unsafe
					{
						fixed (byte* ptr = &rgba[0])
						{
							if (!IL.TextureImage((uint)width, (uint)height, 1, 4, (uint)ImageFormat.RGBA, (uint)PrimitiveType.UInt8, new IntPtr(ptr)))
							{
								throw new ILWrapperException((ErrorType)IL.GetError());
							}
						}
					}

					var size = IL.GetDXTCData(IntPtr.Zero, 0, (uint)format);
					if (size == 0) throw new ILWrapperException((ErrorType)IL.GetError());

					var result = new byte[size];

					unsafe
					{
						fixed (byte* ptr = &result[0])
						{
							if (IL.GetDXTCData(new IntPtr(ptr), size, (uint)format) == 0)
							{
								throw new ILWrapperException((ErrorType)IL.GetError());
							}
						}
					}

					return result;
				}
				finally
				{
					IL.DeleteImage(id);
				}
			}
		}
	}
}
