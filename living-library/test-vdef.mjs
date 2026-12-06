import test from 'node:test';import assert from 'node:assert/strict';import {chapterRecord,fromLocal,restoreLocal,voiceCommand} from './chapter-contract.mjs';
const book={bookId:'book-1',chapterId:'book-1:1',title:'Kaminabend',file:{name:'story.mp3'},durationMs:35000,positionMs:12000};
test('export roundtrip',()=>assert.deepEqual(chapterRecord(JSON.parse(JSON.stringify(fromLocal(book)))),fromLocal(book)));
test('resume after import',()=>assert.equal(restoreLocal({...book,positionMs:0},fromLocal(book)).positionMs,12000));
test('no private fields',()=>assert.throws(()=>chapterRecord({...fromLocal(book),memory:'private'})));
test('invalid positions',()=>{for(const n of [-1,35001,1.5,NaN])assert.throws(()=>chapterRecord({...fromLocal(book),positionMs:n}));});
test('wrong file or chapter',()=>{assert.throws(()=>restoreLocal({...book,chapterId:'other'},fromLocal(book)));assert.throws(()=>restoreLocal({...book,file:{name:'x.wav'}},fromLocal(book)));});
test('no external or absolute paths',()=>{for(const audioRef of ['https://x/a.mp3','../x.mp3','audio/../x.mp3'])assert.throws(()=>chapterRecord({...fromLocal(book),audioRef}));});
test('voice commands and same utterance wake',()=>{assert.deepEqual(voiceCommand('Hey Vero, Was denkst du?'),{type:'question',text:'Was denkst du'});assert.equal(voiceCommand('Hey Vero!').type,'wake');assert.equal(voiceCommand('Vero, hören wir weiter.').type,'resume');assert.equal(voiceCommand('Stopp!').type,'stop');});
