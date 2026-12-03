// Plan-native furniture: all positions relative to room floor slab top, metres.
// Dimensions and block footprints are object-local (apply yaw once).
// y = height above slab; +Z is model front, world north is -Z.
// Only a truthy block is physical; curtain is attached to the wall, not freestanding.
const N = Math.PI;
const E = Math.PI / 2;
const W = -E;
const item = (id, kind, floor, room, x, z, w, d, h, yaw=0, options={}) => Object.freeze({
  id, kind, floor, room, x, z, y:0, w, d, h, yaw, block:Object.freeze([w,d]), ...options
});

export const PLAN_CONTENTS = Object.freeze([
  item('eg-checkout','counter','EG','shop',2.2,2.15,1.66,.61,1.02,0,{label:'Kasse'}),
  item('eg-stage','stage','EG','salon',6.64,-1.69,3.54,1.60,.21,0,{label:'Poetry-Slam'}),
  item('eg-curtain','curtain','EG','salon',6.64,-2.49,3.69,.13,2.37,0,{y:.21,block:null}),
  item('eg-lectern','lectern','EG','salon',7.29,-1.63,.43,.42,1.12,0,{y:.21,block:null}),
  ...[.04,1.04,2.93].flatMap((z,i) => [5.66,6.42,7.53,8.20].map((x,j) =>
    item('eg-salon-chair-'+i+'-'+j,'chair','EG','salon',x,z,.44,.49,.89,N))),
  item('eg-salon-table','table','EG','salon',7.56,4.36,1.46,.54,.73,0),
  item('eg-back-shelf-a','shelf','EG','backroom',2.32,-4.75,1.47,.40,2.05,0),
  item('eg-back-shelf-b','shelf','EG','backroom',4.00,-4.75,1.47,.40,2.05,0),
  item('eg-back-table','table','EG','backroom',5.75,-4.38,1.35,.58,.77,0,{label:'Büchertisch'}),
  item('eg-wc-sink','sink','EG','staff-wc',8.49,-2.99,.34,.39,.85,W),
  item('eg-wc-toilet','toilet','EG','staff-wc',7.93,-4.61,.39,.62,.79,0,{label:'Personal-WC'}),
  item('ug-archive-north-a','shelf','UG','archive',-7.72,-4.70,1.66,.47,2.18,0),
  item('ug-archive-north-b','shelf','UG','archive',-5.76,-4.70,1.66,.47,2.18,0),
  item('ug-archive-north-c','shelf','UG','archive',-3.78,-4.70,1.66,.47,2.18,0),
  item('ug-archive-west','shelf','UG','archive',-8.51,-2.77,1.51,.44,2.18,E),
  item('ug-archive-central','shelf','UG','archive',-5.82,-2.72,2.05,.44,1.78,E,{label:'Archiv'}),
  item('ug-workbench','workbench','UG','workshop',-7.48,4.50,2.18,.73,.92,N,{label:'Werkbank'}),
  item('ug-workshop-west','shelf','UG','workshop',-8.48,1.95,1.55,.47,1.83,E),
  item('ug-press','press','UG','press',-.29,3.47,1.25,1.00,1.77,0,{label:'Buchpresse'}),
  item('ug-storage-north','shelf','UG','storage',4.25,-4.69,1.70,.47,1.94,0,{label:'Lager'}),
  item('ug-storage-east','shelf','UG','storage',5.39,-3.22,1.61,.48,1.94,W),
  item('ug-storage-crate','crate','UG','storage',4.77,-2.02,.58,.55,.44,0),
  item('ug-vault-safe','safe','UG','vault',4.88,.84,.83,.62,1.26,W,{label:'Eiserner Tresor'}),
]);
