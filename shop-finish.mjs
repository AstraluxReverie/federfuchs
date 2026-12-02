export const shopFinishChunks=Object.freeze([
  'ShopFloorboards','ShopBeams','ShopPerimeter','ShopShelfWestEntrance','ShopShelfWestRear',
  'ShopShelfRearWestA','ShopShelfRearWestB','ShopWindowSofa','ShopLampFixtures','ShopLibraryLadder','ShopSparseIvy'
]);
export const shopFinishObstacles=Object.freeze([
  Object.freeze({name:'Bibliotheksleiter',x0:-8.16,x1:-7.79,z0:1.64,z1:2.32}),
  Object.freeze({name:'Fenstersofa',x0:2.72,x1:5.28,z0:4.20,z1:5.09})
]);
export function reachesShopFixture(x,z,radius=0,ladder=true){
  return shopFinishObstacles.some((o,i)=>(ladder||i!==0)&&x>o.x0-radius&&x<o.x1+radius&&z>o.z0-radius&&z<o.z1+radius);
}
