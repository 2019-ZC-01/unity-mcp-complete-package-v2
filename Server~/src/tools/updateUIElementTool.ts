import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Enhanced schema validation for UI element updates
const updateUIElementParamsSchema = z.object({
  canvasPath: z.string().describe('Path to the UI element in the Unity hierarchy'),
  elementType: z.string().describe('Type of UI element (Text, Image, Button, Slider, Toggle, InputField, etc.)'),
  properties: z.object({
    // Text properties
    text: z.string().optional(),
    placeholder: z.string().optional(),
    
    // Color properties (can be hex string or RGBA object)
    color: z.union([
      z.string(),
      z.object({
        r: z.number().min(0).max(1),
        g: z.number().min(0).max(1),
        b: z.number().min(0).max(1),
        a: z.number().min(0).max(1).optional()
      })
    ]).optional(),
    normalColor: z.union([
      z.string(),
      z.object({
        r: z.number().min(0).max(1),
        g: z.number().min(0).max(1),
        b: z.number().min(0).max(1),
        a: z.number().min(0).max(1).optional()
      })
    ]).optional(),
    
    // Numeric properties
    fontSize: z.number().optional(),
    fillAmount: z.number().min(0).max(1).optional(),
    value: z.number().optional(),
    minValue: z.number().optional(),
    maxValue: z.number().optional(),
    
    // Boolean properties
    enabled: z.boolean().optional(),
    interactable: z.boolean().optional(),
    active: z.boolean().optional(),
    isOn: z.boolean().optional(),
    
    // Asset properties
    sprite: z.string().optional(),
    
    // Transform properties
    anchoredPosition: z.object({
      x: z.number(),
      y: z.number()
    }).optional(),
    sizeDelta: z.object({
      x: z.number(),
      y: z.number()
    }).optional(),
    rotation: z.object({
      x: z.number(),
      y: z.number(),
      z: z.number()
    }).optional(),
    scale: z.object({
      x: z.number(),
      y: z.number(),
      z: z.number()
    }).optional(),
    
    // GameObject properties
    name: z.string().optional()
  }).describe('Properties to update on the UI element')
});

export function registerUpdateUIElementTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
  const toolName = 'update_ui_element';
  const toolDescription = 'Modify UI Canvas elements including text, images, buttons for HUD resource levels, crew status, and mission progress';
  
  logger.info(`Registering Second Generation tool: ${toolName}`);
  
  server.tool(toolName, toolDescription, updateUIElementParamsSchema.shape, async (params: any) => {
    try {
      // Enhanced validation logging from archive patterns
      logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
      
      const validatedParams = updateUIElementParamsSchema.parse(params);
      
      // Progressive execution with enhanced error handling
      logger.info(`${toolName} validation passed, executing via proper Unity bridge...`);
      logger.info(`Updating UI element at path: ${validatedParams.canvasPath}, type: ${validatedParams.elementType}`);
      
      const response = await mcpUnity.sendRequest({
        method: toolName,
        params: validatedParams,
        timeout: 30000
      });
      
      logger.info(`${toolName} completed successfully via McpToolBase`);
      
      return {
        content: [{
          type: 'text',
          text: JSON.stringify(response, null, 2)
        }]
      };
    } catch (error) {
      // Enhanced error reporting from archive analysis
      logger.error(`Second Generation tool FAILED: ${toolName}`, {
        error: error,
        params: params,
        architecture: 'McpToolBase_inheritance'
      });
      
      if (error instanceof z.ZodError) {
        logger.error(`Schema validation failed for ${toolName}:`, error.errors);
        return {
          content: [{
            type: 'text',
            text: `Schema validation failed: ${JSON.stringify(error.errors, null, 2)}`
          }],
          isError: true
        };
      }
      
      return {
        content: [{
          type: 'text',
          text: `Error executing ${toolName}: ${error instanceof Error ? error.message : String(error)}`
        }],
        isError: true
      };
    }
  });
  
  logger.info(`Successfully registered Second Generation tool: ${toolName}`);
}