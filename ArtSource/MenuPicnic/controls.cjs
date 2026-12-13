// Vector artwork for the main menu. Run from the repository root with @resvg/resvg-js.
const {Resvg} = require('@resvg/resvg-js');
const fs = require('node:fs');
const out = 'TuanTuanTown/Assets/_Project/Art/UI/Resources/MenuPicnic';
function paint(name, width, height, shapes, zoom = 2) {
    const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${width} ${height}" stroke-linejoin="round" stroke-linecap="round">${shapes}</svg>`;
    fs.writeFileSync(out+'/'+name+'.png', new Resvg(svg,{fitTo:{mode:'zoom',value:zoom}}).render().asPng());
}
const repeat = (n, draw) => Array.from({length:n}, (_,i)=>draw(i)).join('');
const star = '<path d="M0 -12 Q2 -2 10 0 Q2 2 0 12 Q-2 2 -10 0 Q-2 -2 0 -12Z"/>';
const bloom = (x,y,s,c) => `<g transform="translate(${x} ${y}) scale(${s}) rotate(20)">
${repeat(5,i=>`<ellipse transform="rotate(${72*i})" cy="-9" rx="6" ry="8" fill="${c}"/>`)}
<circle r="5.4" fill="#FFBE50"/></g>`;
// Scalloped edge follows a soft curve. The extended paper above and below
// the reference canvas also covers 4:3 and tall window layouts.
const edge = y => 471+22*Math.cos((y-540)*Math.PI/610);
const curve = repeat(37, i => `L${edge(i*30)} ${i*30}`);
const lace = repeat(37, i => `<circle cx="${edge(i*30)}" cy="${i*30}" r="18"/>`);
paint('Cloth',524,1080,`
<defs>
 <pattern id="checks" width="44" height="44" patternUnits="userSpaceOnUse">
 <rect width="44" height="44" fill="#fffae9"/><path d="M0 0h22v44H0z M0 0h44v22H0z" fill="#ffb694" opacity=".12" fill-rule="evenodd"/>
 <rect width="22" height="22" fill="#ff9976" opacity=".16"/>
 </pattern>
 <g id="lace">${lace}<path d="M0 0${curve}L0 1080Z"/></g>
</defs>
<use href="#lace" x="5" fill="#793014" opacity=".12"/>
<use href="#lace" fill="#fffaf2"/>
<path d="M0 0${curve}L0 1080Z" fill="url(#checks)"/>
<path d="M${edge(0)} 0${curve}" fill="none" stroke="#ffdbbf" stroke-width="3"/>
<path d="M${edge(0)} 0${curve}" transform="translate(-10 0)" fill="none" stroke="#e8a67e" stroke-width="2.2" stroke-dasharray="5 7"/>
${repeat(37,i=>`<circle cx="${edge(i*30)+8}" cy="${i*30}" r="2.8" fill="#ffd9bd"/>`)}
${bloom(33,242,1.36,'#ffc3b0')}${bloom(73,218,.60,'#ffdcc5')}${bloom(408,253,.84,'#ffbcad')}
${bloom(440,734,.86,'#ffc3ad')}${bloom(33,791,1.14,'#ffbcab')}${bloom(66,811,.54,'#ffddbe')}
<g fill="#ffc165">${[[68,258],[386,223],[39,513],[433,567],[404,817],[90,778]].map(([x,y])=>`<g transform="translate(${x} ${y}) scale(.73)">${star}</g>`).join('')}</g>
`,1.85);
paint('Start',350,96,`
<defs><linearGradient id="berry" x2="0" y2="1"><stop stop-color="#ff8b90"/><stop offset="1" stop-color="#f25069"/></linearGradient></defs>
<rect x="3" y="8" width="344" height="87" rx="43" fill="#a74831" opacity=".14"/>
<rect x="3" y="2" width="344" height="88" rx="43" fill="#c5434e" stroke="#fff" stroke-width="5"/>
<rect x="4" y="2" width="342" height="81" rx="40" fill="url(#berry)" stroke="#df4759" stroke-width="2"/>
<rect x="11" y="9" width="328" height="67" rx="34" stroke="#ffccd0" stroke-dasharray="4 6" stroke-width="1.7" fill="none"/>
<path d="M21 27Q28 14 44 14" fill="none" stroke="#fff" opacity=".52" stroke-width="4.5"/>
<path d="M51 30Q51 26 55 28L76 41Q80 43 76 46L55 59Q51 61 51 56Z" fill="#fffdf1"/>
<g fill="#ffe8bc" transform="translate(296 41) scale(.81)">${star}</g>
<g fill="#fff" transform="translate(310 51) scale(.46)">${star}</g>`);
const icons = {
  New: `<path d="M22 32v19q0 4 5 4h25q4 0 4-4V32" fill="#ffe5a8"/>
  <path d="M18 32l17-15q4-3 8 .3L60 32q2 3-1 6q-2 2-6-1L39 25 24 37q-4 3-7 0q-2-3 1-5Z" fill="#ff8d7b"/>
  <path d="M33 55V43q0-5 5-5t5 5v12" fill="#ce8c54"/>
  <circle cx="55" cy="49" r="11" fill="#85cf92"/><path d="M55 44v10m-5-5h10" stroke="white" stroke-width="3.2"/>`,
  Saves: `<path d="M18 49V24q0-3 4-3h10l6 6h17q4 0 4 4v18Z" fill="#ffad51"/>
   <rect x="24" y="26" width="29" height="20" rx="3" fill="#fffaf1" transform="rotate(-9 36 37)"/>
   <path d="M18 39q-1-5 4-5h36q4 0 3 5l-3 14q-1 3-5 3H25q-4 0-5-4Z" fill="#ffda7e"/>
   <path d="M40 51q-10-6-7-10q3-3 7 0q5-4 7 0q3 4-7 10Z" stroke-width="2" fill="#ff8290"/>`,
  Settings: `<path d="${repeat(8,i=>[[-.5,17],[-.19,18],[-.15,22],[.15,22],[.19,18],[.5,17]].map(([a,r],j)=>{
    const t=(i+a)*Math.PI/4;return (i+j?'L':'M')+(39+r*Math.sin(t))+','+(38+r*Math.cos(t))}).join(''))}Z" fill="#90d7cf"/>
    <circle cx="39" cy="38" r="8.5" fill="#fffae9"/><path d="M29 30q3-4 8-4" fill="none" stroke="white"/>`,
  Exit: `<rect x="20" y="20" width="28" height="36" rx="4" fill="#fad2a1"/>
  <path d="M24 22l17-5q3-1 3 3v36q0 3-3 2l-17-4Z" fill="#ffa586"/>
  <circle cx="37" cy="39" r="2.6" fill="#fff5b6" stroke-width="1.8"/>
  <path d="M49 38h14m-6-7 7 7-7 7" fill="none" stroke-width="4"/>`
};
for(const [name,art] of Object.entries(icons)) paint(name,78,82,`
 <circle cx="39" cy="44" r="37" fill="#e6bd94" opacity=".45"/>
 <circle cx="39" cy="40" r="37" fill="#ffdda6" stroke="#dfa877" stroke-width="2"/>
 <circle cx="39" cy="37" r="35" fill="#fffdf7" stroke="#ffcf98" stroke-width="2.5"/>
 <g stroke="#844b39" stroke-width="2.8">${art}</g>`,3);
paint('Cloud',200,76,`<path d="M28 68C2 68 0 40 24 38Q24 19 49 26C53 0 103 -6 115 25Q146 12 155 43C195 36 205 64 174 66Q130 72 109 67Q72 76 28 68Z" fill="#fffdfa"/>`);
paint('Heart',40,40,`<path d="M20 36C-13 14 8 -5 20 9C32 -5 53 14 20 36Z" fill="#ff7287" stroke="#fffaf0" stroke-width="3"/>`);
