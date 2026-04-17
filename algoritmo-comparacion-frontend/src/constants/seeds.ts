export const compareSeed = `{
  "left": {
    "diagramId": "v1",
    "nodes": [
      { "id": "api", "type": "service", "label": "API" }
    ],
    "edges": []
  },
  "right": {
    "diagramId": "v2",
    "nodes": [
      { "id": "api", "type": "service", "label": "API Gateway" }
    ],
    "edges": []
  }
}`;

export const mergeSeed = `{
  "base": {
    "diagramId": "base",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "API",
        "properties": { "protocol": "http" }
      }
    ],
    "edges": []
  },
  "left": {
    "diagramId": "left",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "API Gateway",
        "properties": { "protocol": "grpc" }
      }
    ],
    "edges": []
  },
  "right": {
    "diagramId": "right",
    "nodes": [
      {
        "id": "api",
        "type": "service",
        "label": "Public API",
        "properties": { "protocol": "https" }
      }
    ],
    "edges": []
  },
  "nodeChoices": [
    {
      "elementKey": "node:id:api",
      "propertyName": "label",
      "strategy": "KeepLeft"
    },
    {
      "elementKey": "node:id:api",
      "propertyName": "properties.protocol",
      "strategy": "KeepRight"
    }
  ],
  "edgeChoices": []
}`;
