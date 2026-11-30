using System.Numerics;
using System.Xml.Serialization;

namespace KGUI.Controls
{
	public class Image : UIControl
	{
		public int imageWidth = 0;
		public int imageHeight = 0;

		public enum ImageScaleMode
		{
			Stretch,
			Fit,
			Fill,
			LoopX,
			LoopY,
			LoopBoth
		}


		[XmlAttribute("scaleMode")]
		ImageScaleMode scaleMode = ImageScaleMode.Stretch;

		[XmlAttribute("path")]
		string imageUrl = "";

		public override void OnAttributesDeserialized()
		{
			base.OnAttributesDeserialized();
			if (imageUrl != "")
			{
				SetImageUrl(Assets.GetAssetPath(imageUrl), scaleMode);
			}
		}

		public void SetImageUrl(string imageUrl, ImageScaleMode scaleMode = ImageScaleMode.Stretch)
		{
			string newUrl = imageUrl ?? "";
			if (string.IsNullOrWhiteSpace(newUrl)) return;

			this.imageUrl = newUrl;
			this.scaleMode = scaleMode;

			Vector2 textureSize = GetTextureSize(newUrl);
			imageWidth = (int)textureSize.X;
			imageHeight = (int)textureSize.Y;

			// Unset layout size means just use the texture size
			if (Width == 0) Width = imageWidth;
			if (Height == 0) Height = imageHeight;
		}

		public override void Draw()
		{
			base.Draw();

			if (!string.IsNullOrWhiteSpace(BackgroundColor))
			{
				DrawBox(0, 0, Width, Height, GetColor(BackgroundColor));
			}

			if (imageWidth <= 0 || imageHeight <= 0) return;

			if (scaleMode == ImageScaleMode.Stretch)
			{
				DrawTextureRect(imageUrl, 0, 0, Width, Height);
			}
			else if (scaleMode == ImageScaleMode.Fit)
			{
				float imageAspect = (float)imageWidth / imageHeight;
				float controlAspect = (float)Width / Height;

				int drawWidth, drawHeight;
				if (controlAspect > imageAspect)
				{
					drawHeight = Height;
					drawWidth = (int)(Height * imageAspect);
				}
				else
				{
					drawWidth = Width;
					drawHeight = (int)(Width / imageAspect);
				}

				int drawX = (Width - drawWidth) / 2;
				int drawY = (Height - drawHeight) / 2;

				DrawTextureRect(imageUrl, drawX, drawY, drawWidth, drawHeight);
			}
			else if (scaleMode == ImageScaleMode.Fill)
			{
				float imageAspect = (float)imageWidth / imageHeight;
				float controlAspect = (float)Width / Height;

				int drawWidth, drawHeight;
				if (controlAspect < imageAspect)
				{
					drawHeight = Height;
					drawWidth = (int)(Height * imageAspect);
				}
				else
				{
					drawWidth = Width;
					drawHeight = (int)(Width / imageAspect);
				}

				int drawX = (Width - drawWidth) / 2;
				int drawY = (Height - drawHeight) / 2;

				DrawTextureRect(imageUrl, drawX, drawY, drawWidth, drawHeight);
			}
			else if (scaleMode == ImageScaleMode.LoopX || scaleMode == ImageScaleMode.LoopY || scaleMode == ImageScaleMode.LoopBoth)
			{
				int xRepeats = 1;
				int yRepeats = 1;

				if (scaleMode == ImageScaleMode.LoopX || scaleMode == ImageScaleMode.LoopBoth)
				{
					xRepeats = (int)Math.Ceiling((float)Width / imageWidth);
				}
				if (scaleMode == ImageScaleMode.LoopY || scaleMode == ImageScaleMode.LoopBoth)
				{
					yRepeats = (int)Math.Ceiling((float)Height / imageHeight);
				}

				xRepeats = Math.Min(xRepeats, 512);
				yRepeats = Math.Min(yRepeats, 512);

				for (int y = 0; y < yRepeats; y++)
				{
					for (int x = 0; x < xRepeats; x++)
					{
						DrawTexture(imageUrl, x * imageWidth, y * imageHeight);
					}
				}
			}
		}
	}
}