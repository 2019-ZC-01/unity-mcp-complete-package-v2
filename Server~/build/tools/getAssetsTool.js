import * as z from 'zod';

// Define parameter schema for get_assets tool
const getAssetsParamsSchema = z.object({
    path: z.string().optional(),
    assetType: z.string().optional(),
    searchPattern: z.string().optional(),
    mode: z.enum(['all', 'metadata', 'name_only']).optional().default('all'),
    limit: z.number().int().min(1).max(1000).optional().default(100),
    recursive: z.boolean().optional().default(true),
    creation_date_time: z.boolean().optional().default(false),
    size: z.boolean().optional().default(false)
});

export function registerGetAssetsTool(server, mcpUnity, logger) {
    const toolName = 'get_assets';
    const toolDescription = 'Asset search and metadata retrieval - query objects and return all available data with filtering options';
    
    logger.info(`Registering tool: ${toolName}`);
    
    server.tool(toolName, toolDescription, getAssetsParamsSchema.shape, async (params) => {
        try {
            logger.info(`Validating ${toolName} parameters:`, JSON.stringify(params, null, 2));
            
            const validatedParams = getAssetsParamsSchema.parse(params);
            
            logger.info(`${toolName} validation passed, executing via Unity bridge...`);
            
            const response = await mcpUnity.sendRequest({
                method: toolName,
                params: validatedParams,
                timeout: 120000
            });
            
            logger.info(`${toolName} completed successfully`);
            
            return {
                content: [{
                    type: 'text',
                    text: JSON.stringify(response, null, 2)
                }]
            };
        } catch (error) {
            logger.error(`Tool FAILED: ${toolName}`, {
                error: error,
                params: params
            });
            
            if (error instanceof z.ZodError) {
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
    
    logger.info(`Successfully registered tool: ${toolName}`);
}