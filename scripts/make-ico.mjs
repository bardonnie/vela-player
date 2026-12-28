// 用法: node scripts/make-ico.mjs <png 目录> <输出.ico>   把多尺寸 PNG 打成 ICO
import fs from 'fs';
const [dir, out] = process.argv.slice(2);
const sizes = [16, 24, 32, 48, 64, 128, 256], imgs = sizes.map(s => fs.readFileSync(`${dir}/${s}.png`));
const head = Buffer.alloc(6 + 16 * sizes.length); head.writeUInt16LE(1, 2); head.writeUInt16LE(sizes.length, 4);
let off = head.length;
sizes.forEach((s, i) => { const p = 6 + 16 * i; head[p] = head[p + 1] = s % 256; head.writeUInt16LE(1, p + 4); head.writeUInt16LE(32, p + 6); head.writeUInt32LE(imgs[i].length, p + 8); head.writeUInt32LE(off, p + 12); off += imgs[i].length; });
fs.writeFileSync(out, Buffer.concat([head, ...imgs]));
