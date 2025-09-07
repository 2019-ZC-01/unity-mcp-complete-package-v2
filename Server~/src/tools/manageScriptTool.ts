import * as z from 'zod';
import { Logger } from '../utils/logger.js';
import { McpUnity } from '../unity/mcpUnity.js';
import { McpServer } from '@modelcontextprotocol/sdk/server/mcp.js';

// Enhanced schema validation from Second Generation battle-tested patterns
const manageScriptParamsSchema = z.object({
  action: z.enum(['read', 'write', 'update']),
  scriptPath: z.string().min(1).regex(/\.cs$/, 'scriptPath must end with .cs extension'),
  content: z.string().optional(),
  namespace: z.string().optional(),
  script_type: z.enum(['monobehaviour', 'scriptableobject', 'editor', 'standard']).optional()
}).refine((data) => {
  // Enhanced validation: content required for write and update actions
  if ((data.action === 'write' || data.action === 'update') && !data.content) {
    return false;
  }
  return true;
}, {
  message: "content parameter is required for write and update actions"
});

export function registerManageScriptTool(server: McpServer, mcpUnity: McpUnity, logger: Logger) {
  const toolName = 'manage_script';
  const toolDescription = 'Enhanced Unity script management tool - read, write, and update existing Unity scripts with namespace and type support';
  
  logger.info(`Registering Second Generation tool: ${toolName}`);
  
  server.tool(toolName, toolDescription, manageScriptParamsSchema.shape, async (params: any) => {
    try {
      // Enhanced validation logging from archive patterns
      logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
      
      const validatedParams = manageScriptParamsSchema.parse(params);
      
      // Progressive execution with enhanced error handling
      logger.info(`${toolName} validation passed, executing via proper Unity bridge...`);
      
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
