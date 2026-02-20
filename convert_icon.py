from PIL import Image
import os

def create_square_icon(input_path, output_path):
    img = Image.open(input_path).convert('RGBA')
    
    # Resize input image if it's huge (e.g. > 1024)
    if max(img.size) > 1024:
        img.thumbnail((1024, 1024), Image.Resampling.LANCZOS)
        # Save resized version back to input path to reduce size
        img.save(input_path)

    # Calculate target size (square)
    size = max(img.size)
    new_img = Image.new('RGBA', (size, size), (0, 0, 0, 0))
    
    # Calculate position to paste the image centered
    offset = ((size - img.width) // 2, (size - img.height) // 2)
    new_img.paste(img, offset)
    
    # Convert to ICO
    new_img.save(output_path, format='ICO', sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (16, 16)])
    print(f'Icon created: {output_path}')

create_square_icon('QuickFormat/QuickFormat.png', 'QuickFormat/QuickFormat.ico')
