import test from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
const html=readFileSync(new URL('../interior.html',import.meta.url),'utf8');

test('Das Manuskript hat in der Schreibstube einen eigenen interaktiven Gegenstand',()=>{
  assert.match(html,/const manuscript=artifact\('manuscript',MANUSCRIPT_TITLE,[^\n]+levels\.upper/);
  assert.match(html,/folio\(manuscript,/);
  assert.match(html,/manuscript:\['Leseprobe öffnen',\(\)=>readBook\(manuscriptBook\)\]/);
  assert.match(html,/manuscriptBook=library\.findIndex\(book=>book\.title===MANUSCRIPT_TITLE\)/);
});
test('Die Spielfigur winkt, ohne vorzugeben, aus Veros Chat zu sprechen',()=>{
  assert.match(html,/vero:\['Veronimus zuwinken',[^\n]+Spielfigur winkt zurück/);
  assert.match(html,/artifact\('vero',[^\n]+nicht mit[^\n]+Vero-Chat verbunden/);
  assert.doesNotMatch(html,/p.textContent='„Willkommen im Federfuchs!/);
});
