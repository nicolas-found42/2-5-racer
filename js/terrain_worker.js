import { buildTerrain, paintChunk } from './world.js';
import { STAGE_BY_ID } from './countries.js';

let world;
self.onmessage = ({data}) => {
  if (data.stage) {
    world = buildTerrain(STAGE_BY_ID[data.stage]);
    return;
  }
  const {cx, cy} = data;
  const pixels = paintChunk(world, cx, cy);
  self.postMessage({ cx, cy, pixels }, [pixels.buffer]);
};
