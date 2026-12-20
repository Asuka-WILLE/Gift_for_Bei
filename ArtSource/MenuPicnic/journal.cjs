const {chromium}=require("playwright-core");
const path=require('path');
const out=path.resolve(__dirname,'../../TuanTuanTown/Assets/_Project/Resources/CreamJournal');
const rep=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
const rect=(x,y,w,h,r,fill,extra='')=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" rx="'+r+'" fill="'+fill+'" '+extra+'/>';
const dot=(x,y,r,fill)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+fill+'"/>';
const g=(x,y,s,art,rot=0)=>'<g transform="translate('+x+' '+y+') rotate('+rot+') scale('+s+')">'+art+'</g>';
const grad=(id,...colors)=>'<linearGradient id="'+id+'" x2="0" y2="1">'+colors.map((c,i)=>'<stop offset="'+i/(colors.length-1)+'" stop-color="'+c+'"/>').join('')+'</linearGradient>';
const flower=(shade="#fffdf1")=>rep(6,i=>g(0,0,1,dot(0,-5.5,3.8,shade),i*60))+dot(0,0,3.6,'#ffb835');
const sparkle='<path d="M0-10Q1-2 8 0Q1 2 0 10Q-1 2-8 0Q-1-2 0-10"/>';
const shadow='<filter id="s" x="-30%" y="-30%" width="170%" height="170%"><feDropShadow dx="1" dy="4" stdDeviation="3" flood-color="#7a4320" flood-opacity=".23"/></filter>';
const brass='<ellipse cx="41" cy="2" rx="9.2" ry="9" fill="#f0d8ae"/>'+dot(41,0,7.8,'#b38b5b')+dot(41,1,6.6,'#63503d')+
'<path d="M40 2Q3 11 12-5L19-9" stroke="#7e4d25" stroke-linecap="round" stroke-width="9" fill="none" opacity=".34"/>'+
rect(8,-6,37,11,5.5,'url(#gold)','stroke="#bc7536" stroke-width="1.2"')+rect(12,-4,27,2,1,'#fff6d3');
const sprig='<path d="M0 0Q18 0 35-12" stroke="#9eb283" stroke-width="1.8" fill="none"/><path fill="#96b883" d="M12-2Q-2-4 0-13Q9-13 12-2M22-6Q12-10 15-17Q22-16 22-6M19-4Q12 8 4 3Q4-2 19-4M27-7Q36-9 38-4Q34 2 27-7"/>'+g(37,-13,.88,flower('#ffbda1'));
const cover='<defs>'+shadow+grad("gold","#efac49","#ffef97","#f2ad47","#d07b32")+grad("cream","#fff9e7","#fffdf5","#fff6e4")+
'<pattern id="grid" width="24" height="24" patternUnits="userSpaceOnUse"><path d="M0 6H24M6 0V24" stroke="white" opacity=".21" stroke-width="12"/></pattern>'+
'<pattern id="dots" width="16" height="16" patternUnits="userSpaceOnUse">'+dot(8,8,1,'#eed5b0')+'</pattern></defs>'+
'<g filter="url(#s)">'+rect(17,21,482,682,34,'#386d55','stroke="#376449" stroke-width="2"')+rect(17,16,482,681,34,'#83c4a1','stroke="#f0ffda" stroke-width="2.5"')+rect(18,17,480,679,33,'url(#grid)')+
rep(3,i=>rect(24-i,34-i*5,464,652,28,i===2?'url(#cream)':'#fff1cd','stroke="#e7c494" stroke-width="1.6"'))+'</g>'+
rect(25,27,458,645,26,'none','stroke="white" stroke-width="5"')+rect(34,36,440,627,19,'url(#dots)','opacity=".4"')+
rect(34,36,440,627,19,'none','stroke="#e9bf91" stroke-width="1.6" stroke-dasharray="4 6" stroke-linecap="round"')+
rep(5,i=>g(0,92+i*127,1,brass+g(0,23,1,brass)))+
'<path filter="url(#s)" d="M407 17H446V82L426 69L407 82Z" fill="#f38071" stroke="#fff9dd" stroke-width="2.4" stroke-linejoin="round"/><path d="M412 20V73L426 64L441 73V20" fill="none" stroke="#ffddbf" stroke-width="1.4" stroke-dasharray="3 3"/>'+
g(426,43,1.1,flower())+g(88,64,1.25,flower("#ffbc9f"),15)+'<g fill="#ffbd47">'+g(108,79,.67,sparkle)+g(364,57,.8,sparkle)+g(75,225,1,sparkle)+'</g>'+
g(178,645,.96,sprig)+g(346,645,.96,'<g transform="scale(-1 1)">'+sprig+'</g>')+
'<path d="M91 613H433" stroke="#e4bd91" stroke-dasharray="3 6" stroke-width="1.5" stroke-linecap="round"/>';
const play='<defs>'+shadow+grad('mint','#4eae8a','#27836b','#237560')+'</defs>'+
'<g filter="url(#s)">'+rect(5,4,362,76,38,'#165948','stroke="white" stroke-width="5"')+rect(5,2,362,72,36,"url(#mint)")+'</g>'+
rect(12,9,348,58,29,"none",'stroke="#cdffdf" stroke-opacity=".84" stroke-width="1.6" stroke-dasharray="5 5" stroke-linecap="round"')+
'<path d="M33 10Q39 7 49 7H96" stroke="#9be4bf" stroke-width="3" stroke-linecap="round" fill="none"/><path d="M48 26Q48 21 53 24L72 35Q77 38 72 41L53 52Q48 55 48 50Z" fill="#fffce7"/>'+
'<g fill="#ffeb9c">'+g(310,36,1.1,sparkle)+g(324,47,.6,sparkle)+'</g>'+dot(326,28,2.8,"#fff8df");
const tree=(color,fruit)=>'<path d="M0 0V-30" stroke="#965438" stroke-width="5"/><path d="M0-9L-7-16M0-12L6-20" stroke="#965438" stroke-width="2"/>'+
dot(-7,-24,11,color)+dot(7,-23,10,color)+dot(0,-34,12,color)+dot(-8,-26,2.5,fruit)+dot(6,-22,2.6,fruit)+dot(3,-37,2.4,fruit);
const home='<path d="M-19 0V-23L-2-38 17-23V0Z" fill="#ffe7ae"/><path d="M-19 0V-23L-2-38 6-25V0Z" fill="#fffbdf"/>'+rect(8,-45,6,14,1,"#a9593d")+rect(7,-46,8,3,1,"#fffbdf")+
'<path d="M-25-22L-5-42H10L23-21 5-20-5-34-19-20Z" fill="#ec6351" stroke="#cb5040" stroke-linejoin="round" stroke-width="2"/>'+rect(-11,-15,10,17,5,"#ad5d35")+rect(8,-15,7,8,1,"#62b8b1")+dot(-5,-24,3,'#ffc03c');
const mill='<path d="M-12 0L-7-37H7L12 0" fill="#fff9cf"/><path d="M-10-35L0-50 10-35Z" fill="#bf6743"/>'+rect(-3,-11,6,13,3,'#92573a')+g(0,-32,1,rep(4,i=>g(0,0,1,'<path d="M0 0V-26H7V-9H0" stroke="#a5754b" stroke-width="1.5" fill="#fff"/>',90*i))+dot(0,0,3,"#e48a45"),32);
const cloud=dot(-10,0,7,'white')+dot(1,-4,11,'white')+dot(12,0,7,'white')+rect(-23,0,46,7,4,'white');
const scene=dot(103,26,16,"#fff6ac")+g(23,20,.74,cloud)+g(187,27,1,cloud)+g(324,18,.8,cloud)+
'<path d="M0 60Q56 20 121 49T249 48T380 39V96H0Z" fill="#acd5aa"/><path d="M0 72Q68 27 146 55T288 53T385 50V98H0Z" fill="#8bbd78"/>'+
g(18,74,.8,tree('#519b76','#90c66f'))+g(31,72,.56,tree('#74b55f','#fbe193'))+g(95,74,1.11,tree('#ee8d88','#ffcc9a'))+g(55,74,.99,home)+
g(252,64,.78,tree('#50966a','#acd66b'))+g(274,65,.92,mill)+g(346,68,1.17,tree('#ee8d88','#ffd89c'))+
'<path fill="#b6d96f" d="M0 72Q50 62 108 73T242 67T372 60V99H0Z"/><path fill="#fff1bb" d="M53 69Q67 74 48 83T50 100H78Q48 90 61 83T58 69Z"/>'+
'<path fill="#77ced5" d="M198 60Q237 64 201 69Q132 77 184 96H275Q162 80 207 72Q246 64 198 60Z"/><path stroke="white" stroke-linecap="round" d="M187 78h9m-7 6h12m-4-10h8"/>'+
'<path fill="#75b76d" d="M0 82Q12 74 45 96H0ZM72 98Q113 69 165 99ZM236 98Q318 60 380 80V99Z"/>'+
rep(25,i=>g(i*15+6,77+Math.sin(i*18)*7,.16+.12*(i%3),i==3||i==12||i==13||i==14?'':flower(i%4?'#fffce4':'#ffac76')));
function postcard(saved){
return '<defs>'+grad('sky','#95d9ec','#fffacd')+'<clipPath id="frame">'+rect(6,6,saved?118:360,88,saved?13:17,"white")+'</clipPath></defs>'+
rect(2,3,368,96,22,"#eddbb8")+rect(2,1,368,96,22,"#fffdf5",'stroke="#e5c999" stroke-width="1.5"')+
'<g clip-path="url(#frame)">'+rect(0,0,372,98,0,'url(#sky)')+scene+'</g>'+(saved?'<path stroke="#e3c496" stroke-width="1.6" stroke-dasharray="3 4" d="M134 10V90"/><path d="M345 45l6 6-6 6" fill="none" stroke="#ae8158" stroke-width="2.8" stroke-linecap="round" stroke-linejoin="round"/>':'');
}
(async()=>{
const browser=await chromium.launch({executablePath:'C:/Program Files/Google/Chrome/Application/chrome.exe'});
try{
const page=await browser.newPage({deviceScaleFactor:2});
for(const [name,width,height,art] of [['cover',514,720,cover],['play',372,88,play],['postcard',372,100,postcard(false)],['village',372,100,postcard(true)]]){
await page.setViewportSize({width,height});
await page.setContent('<style>*{margin:0}svg{display:block}</style><svg xmlns="http://www.w3.org/2000/svg" width="'+width+'" height="'+height+'">'+art+'</svg>');
await page.screenshot({path:path.join(out,'journal_'+name+'.png'),omitBackground:true});
}
}finally{await browser.close()}
})();

