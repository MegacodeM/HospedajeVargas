// Medición de bytes y gzip real de un build existente; no modifica el build.
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const root = path.resolve(process.argv[2] ?? path.join(__dirname, '../.t25-build'));
function walk(dir) {
  return fs.readdirSync(dir, { withFileTypes: true }).flatMap(entry => {
    const full = path.join(dir, entry.name);
    return entry.isDirectory() ? walk(full) : [full];
  });
}
const files = walk(root);
const js = files.filter(p => p.endsWith('.js')).map(p => {
  const data = fs.readFileSync(p);
  return { archivo: path.relative(root, p).replaceAll('\\', '/'), bytes: data.length, gzipBytes: zlib.gzipSync(data, { level: 9 }).length };
}).sort((a, b) => a.archivo.localeCompare(b.archivo));
const images = files.filter(p => /\.(webp|png|jpe?g)$/i.test(p)).map(p => ({
  archivo: path.relative(root, p).replaceAll('\\', '/'), bytes: fs.statSync(p).size
})).sort((a, b) => a.archivo.localeCompare(b.archivo));
console.log(JSON.stringify({ metodo: 'gzip nivel 9 sobre bytes del build; no mide transferencias HTTP ni LCP', js, images }, null, 2));
