# -*- coding: utf-8 -*-
"""Reduz as texturas de um .glb para o visualizador em three.js caber num celular (decisão #166).

Uso: python reduzir_glb.py <entrada.glb> <saida.glb> [lado_maximo=512] [qualidade=80]
Só mexe nas imagens embutidas (reamostra e regrava em WebP); malhas, nós e materiais saem iguais.
"""
import io, json, struct, sys
from PIL import Image

def main(src, dst, limit=512, quality=80):
    data = open(src, 'rb').read()
    magic, version, _ = struct.unpack('<4sII', data[:12])
    assert magic == b'glTF' and version == 2, 'não é um .glb versão 2'
    n, _ = struct.unpack('<I4s', data[12:20])
    doc = json.loads(data[20:20 + n])
    start = 20 + n
    m, kind = struct.unpack('<I4s', data[start:start + 8])
    assert kind == b'BIN\x00', 'o .glb não tem bloco binário'
    blob = data[start + 8:start + 8 + m]
    views = doc['bufferViews']
    parts = [blob[v.get('byteOffset', 0):v.get('byteOffset', 0) + v['byteLength']] for v in views]
    shrunk = 0
    for image in doc.get('images', []):
        if 'bufferView' not in image:
            continue
        i = image['bufferView']
        picture = Image.open(io.BytesIO(parts[i]))
        picture.load()
        if max(picture.size) > limit:
            scale = limit / max(picture.size)
            picture = picture.resize((max(1, round(picture.width * scale)), max(1, round(picture.height * scale))), Image.LANCZOS)
            shrunk += 1
        if picture.mode not in ('RGB', 'RGBA'):
            picture = picture.convert('RGBA' if 'A' in picture.getbands() or picture.mode == 'P' else 'RGB')
        out = io.BytesIO()
        picture.save(out, 'WEBP', quality=quality, method=4)
        parts[i] = out.getvalue()
        image['mimeType'] = 'image/webp'
    body = bytearray()
    for v, part in zip(views, parts):
        while len(body) % 4:
            body.append(0)
        v['byteOffset'] = len(body)
        v['byteLength'] = len(part)
        body += part
    while len(body) % 4:
        body.append(0)
    doc['buffers'][0]['byteLength'] = len(body)
    head = json.dumps(doc, ensure_ascii=False, separators=(',', ':')).encode('utf-8')
    head += b' ' * (-len(head) % 4)
    total = 12 + 8 + len(head) + 8 + len(body)
    with open(dst, 'wb') as f:
        f.write(struct.pack('<4sII', b'glTF', 2, total))
        f.write(struct.pack('<I4s', len(head), b'JSON')); f.write(head)
        f.write(struct.pack('<I4s', len(body), b'BIN\x00')); f.write(body)
    print('reduzir: %d imagens, %d reamostradas para %d px; %.1f MB -> %.1f MB' % (
        len(doc.get('images', [])), shrunk, limit, len(data) / 1048576, total / 1048576))

if __name__ == '__main__':
    a = sys.argv[1:]
    if len(a) < 2:
        sys.exit(__doc__)
    main(a[0], a[1], int(a[2]) if len(a) > 2 else 512, int(a[3]) if len(a) > 3 else 80)
