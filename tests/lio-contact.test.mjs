import test from 'node:test';
import assert from 'node:assert/strict';
import {lioPadSurface,lioContactAlpha,createLioContact} from '../lio-contact.mjs';
import * as THREE from '../vendor/three.module.min.js';
test('Lios Kontaktschatten liegt an der Kissenwölbung und endet vor dessen Rand',()=>{
 const contact=createLioContact(THREE),p=contact.geometry.attributes.position;
 assert(Math.abs(lioPadSurface(0,-.045)-.102)<1e-8);
 assert(lioContactAlpha(-.059,.091)>.4&&lioContactAlpha(.059,.091)>.4);
 assert.equal(lioContactAlpha(.4,0),0);
 assert(lioContactAlpha(0,.16)<.1);
 for(let i=0;i<p.count;i++)assert(Math.abs(p.getY(i)-lioPadSurface(p.getX(i),p.getZ(i))-.0017)<1e-7);
 assert.equal(contact.material.depthWrite,false);
 assert.equal(contact.material.map.image.width,80);
});
