import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath,pathToFileURL} from 'node:url';
const dir=path.dirname(fileURLToPath(import.meta.url));
const {Workbook,SpreadsheetFile}=await import(pathToFileURL(process.argv[2]+'/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs').href);
const data=JSON.parse(await fs.readFile(path.join(dir,'model.json'),'utf8')),wb=Workbook.create();
const sh={},queue=[],widths={},palette={ink:'#19382F',green:'#285847',gold:'#D6AC66',muted:'#445F57',pale:'#EDF3ED',blue:'#1C547E'};
const fr=x=>x && typeof x==='object'&&'f' in x;
const val=x=>fr(x)?x.v:x;
function col(i){let s='';while(i){i--;s=String.fromCharCode(65+i%26)+s;i=Math.floor(i/26)}return s}
function r(s,row,c,n,m){return s.getRangeByIndexes(row,c,n,m)}
function textBand(s,range,value,color,size){const a=s.getRange(range);a.merge();a.values=[[value]];a.format.fill=color;a.format.font={name:'Calibri',bold:true,color:'#FFFFFF',size};a.format.verticalAlignment='center'}
function styleheader(a){a.format.fill=palette.green;a.format.font={name:'Calibri',bold:true,color:'#FFFFFF',size:10};a.format.wrapText=true;a.format.verticalAlignment='center'}
function put(s,row,cc,matrix){
 const height=matrix.length,width=matrix[0].length;const a=r(s,row,cc,height,width);a.values=matrix.map(x=>x.map(y=>val(y)??null));
 for(let j=0;j<width;j++){let start=-1;for(let i=0;i<=height;i++){
 if(i<height && fr(matrix[i][j])){if(start<0)start=i}
 else if(start>=0){queue.push([s,row+start,cc+j,matrix.slice(start,i).map(x=>['='+x[j].f])]);start=-1}
 }}
}
for(const n of data.order)sh[n]=wb.worksheets.add(n);
for(const [ww,n] of data.order.entries()){
 const s=sh[n];s.showGridLines=false;
 if(n==='Dashboard')continue;
 const {h,r:rows,sub}=data.sheets[n],N=rows.length,last=N+4,w=h.length;
 const title=n==='Guide'?'Lese- und Pflegehinweise':n;
 const limit= Math.min(w,7);
 textBand(s,'A1:'+col(limit)+'1',title,palette.ink,20);
 s.getRange('1:1').format.rowHeight=36;
 textBand(s,'A2:'+col(Math.min(w,Math.max(5,limit)))+'2',sub,'#365E50',10);
 s.getRange('2:2').format.rowHeight=34;s.getRange('A2').format.wrapText=true;
 put(s,3,0,[h]);put(s,4,0,rows);
 const t=s.tables.add('A4:'+col(w)+last,true,data.tables[n]||'OathTable_'+ww);t.name=data.tables[n]||'OathTable_'+ww;t.style='TableStyleMedium4';
 const area=r(s,4,0,N,w);area.format.font={name:'Calibri',size:10,color:'#203E34'};area.format.wrapText=true;area.format.verticalAlignment='center';
 const ws=[];
 for(let j=0;j<w;j++){const ls=rows.map(l=>String(val(l[j])??'').split('\n').reduce((a,b)=>Math.max(a,b.length),0)).sort((a,b)=>a-b);const p=ls[Math.floor(ls.length*.82)];
 let wid=Math.min(65,Math.max(h[j].length+4,Math.min(62,p*.96+4),12));
 if(j===0)wid=Math.max(17,wid);if(n==='Content Production'&&j>=6&&j<24)wid=Math.max(13,h[j].length+3);
 if(n==='Guide'&&j===1)wid=110;if(n==='Raw Asset Fields'&&j===4)wid=110;
 if(n==='Asset Links'&&j===4)wid=86;
 if(n==='Production Recipes'&&j>0)wid=Math.max(12,h[j].length+3);
 if(['Kosten','HP','ATK','DEF','Realistisch h','Entwurf','Gesamt','Ist'].includes(h[j]))wid=Math.max(13,h[j].length+3);
 ws.push(wid);s.getRange(col(j+1)+'1:'+col(j+1)+last).format.columnWidth=wid;
 if(h[j].includes('Fortschritt'))r(s,4,j,N,1).setNumberFormat('0%');
 if(n==='Class Balancing'&&[2,3,4].includes(j)||n==='Effort Estimation'&&j>2||n==='Development Roadmap'&&j>=6&&j<=9)r(s,4,j,N,1).setNumberFormat('#,##0.##');
 }
 widths[n]=ws;
 let prev=-1,from=0;for(let i=0;i<=N;i++){let ht=0;if(i<N){const lines=Math.max(...rows[i].map((x,j)=>String(val(x)??'').split('\n').reduce((a,t)=>a+Math.max(1,Math.ceil(t.length/(ws[j]*.89))),0)));ht=Math.min(360,Math.max(25,lines*15+8))}
 if(ht!==prev&&i>from){r(s,4+from,0,i-from,1).format.rowHeight=prev;from=i}prev=ht}
 styleheader(r(s,3,0,1,w));s.getRange('4:4').format.rowHeight=33;s.freezePanes.freezeRows(4);
 for(const [j,k] of h.entries()){
 if(k==='Priorität'||k==='Status'||(n==='Content Production'&&j>=6&&j<24)){
 const series=k==='Priorität'?['P0','P1','P2','P3']:['Offen','In Arbeit','Fertig','Blockiert',...(n==='Content Production'?['Belegt','Entfällt']:[])];
 const q=r(s,4,j,N,1);q.dataValidation={rule:{type:'list',values:series}};q.format.font.color=palette.blue;
 if(k==='Status'||k==='Priorität'||(n==='Content Production'&&j===6)){let band=n==='Content Production'&&j===6?s.getRange('G5:X'+last):q;const anch=col(j+1)+'5';for(const [k,v] of (series[0]==='P0'?[['P0','#F8DFC1']]:[['Blockiert','#F7D6CD'],['Fertig','#C9E8D8'],['In Arbeit','#F8E9C7']]))band.conditionalFormats.addCustom('='+anch+'="'+k+'"',{fill:v})}
 }}
}
const d=sh.Dashboard;d.showGridLines=false;for(const [i,w] of [36,31,75,4,20,17,12,12].entries())d.getRange(col(i+1)+'1:'+col(i+1)+'46').format.columnWidth=w;
textBand(d,'A1:F1','Oathwood Realms',palette.ink,27);d.getRange('1:1').format.rowHeight=48;textBand(d,'A2:F2',data.dash[1][0],palette.green,12);d.getRange('2:2').format.rowHeight=30;
for(let i=2;i<data.dash.length;i++){if(!data.dash[i].length)continue;put(d,i,0,[data.dash[i]]);}
styleheader(d.getRange('A3:C3'));styleheader(d.getRange('A16:C16'));styleheader(d.getRange('E16:F16'));d.getRange('A4:C13').format.rowHeight=28;d.getRange('B4:B11').format.font={bold:true,size:14,color:palette.ink};d.getRange('B8:B11').setNumberFormat('#,##0.##');d.getRange('A4:A13').format.fill=palette.pale;d.getRange('C4:C13').format.wrapText=true;d.getRange('A12:C13').format.rowHeight=38;
for(const [nm,ran,pos,title,colors] of [['type','A16:C20',['A23','C37'],'Kartenpool nach Typ',['#77A18B','#BA8741']],['class','E16:F20',['E23','I37'],'Klassen und ungebundene Karten',['#527E6C']]]){
 const chart=d.charts.add('bar',d.getRange(ran));chart.title=title;chart.setPosition(...pos);chart.titleTextStyle.fontSize=14;chart.legend={position:'bottom'};for(const [j,ser] of chart.series.items.entries())ser.fill=colors[j];chart.yAxis={numberFormatCode:'0'};
}
d.getRange('B7').setNumberFormat('0.0%');sh['Content Production'].getRange('AA5:AA620').setNumberFormat('0.0%');sh['Development Backlog'].getRange('L5:L100').setNumberFormat('0%');d.freezePanes.freezeRows(3);
for(const [s,i,j,vals] of queue)r(s,i,j,vals.length,1).formulas=vals;
console.log('Written',queue.length,'formula groups');wb.recalculate();
console.log('Dashboard',JSON.stringify(d.getRange('B4:B11').values));
await fs.mkdir(path.join(dir,'preview'),{recursive:true});
for(const n of data.order){
 try{const blob=await wb.render({sheetName:n,range:n==='Dashboard'?'A1:I37':('A1:'+col(Math.min(data.sheets[n].h.length,7))+'7'),scale:n==='Dashboard'?.72:.48,format:'png'});await fs.writeFile(path.join(dir,'preview',n.replace(/[^a-zA-Z]/g,'')+'.png'),new Uint8Array(await blob.arrayBuffer()))}catch(e){console.log('Render',n,String(e).slice(0,180))}
}
const out=await SpreadsheetFile.exportXlsx(wb);await out.save(path.join(dir,'draft.xlsx'));console.log('Export complete');

