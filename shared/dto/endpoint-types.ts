export type HttpMethod = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE' | 'QUERY';

/** Methods that carry a JSON request body; GET/DELETE requests put everything in the URL. */
export const METHODS_WITH_BODY: readonly HttpMethod[] = ['POST', 'PUT', 'PATCH', 'QUERY'];

/** Safe (read-only) methods: no side effects, so the api never takes the per-room lock for them. */
export const SAFE_METHODS: readonly HttpMethod[] = ['GET', 'QUERY'];

/** Union of `{param}` names in a route template, e.g. `'rooms/{roomId}'` → `'roomId'`. */
type PathParamNames<Path extends string> =
	Path extends `${string}{${infer Param}}${infer Rest}` ? Param | PathParamNames<Rest> : never;

/** The typed path-parameter object for a route template (`{}` when the route has none). */
export type PathParams<Path extends string> = { [K in PathParamNames<Path>]: string };

/**
 * One API endpoint. `_types` is a phantom marker — never assigned at runtime — that carries
 * the request/response/query types so both sides get full inference from the same value.
 */
export interface Endpoint<Path extends string, TReq, TRes, TQuery = void> {
	/** Azure Function name — stable, it identifies the function in the portal and in logs. */
	readonly name: string;
	readonly method: HttpMethod;
	/** Route template relative to `/api/`, with `{param}` segments. */
	readonly path: Path;
	/** Phantom type carrier — do not read or assign. */
	readonly _types?: { req: TReq; res: TRes; query: TQuery };
}

export type AnyEndpoint = Endpoint<string, any, any, any>;

export type EndpointRequest<E extends AnyEndpoint> = E extends Endpoint<any, infer TReq, any, any> ? TReq : never;
export type EndpointResponse<E extends AnyEndpoint> = E extends Endpoint<any, any, infer TRes, any> ? TRes : never;
export type EndpointQuery<E extends AnyEndpoint> = E extends Endpoint<any, any, any, infer TQuery> ? TQuery : never;
export type EndpointParams<E extends AnyEndpoint> = E extends Endpoint<infer Path, any, any, any> ? PathParams<Path> : never;

/**
 * Builds a typed endpoint. Curried because TypeScript cannot partially infer generics:
 * the first call fixes the request/response (and optional query) types, the second infers
 * the route template as a literal so its `{param}` segments stay typed.
 */
export const endpoint = <TReq, TRes, TQuery = void>() =>
	<Path extends string>(name: string, method: HttpMethod, path: Path): Endpoint<Path, TReq, TRes, TQuery> =>
		({ name, method, path });

type JsonPayload<T> = T extends { content: { 'application/json': infer Body } } ? Body : void;
type RequestOf<O> = O extends { requestBody: infer B } ? JsonPayload<B> : void;
type QueryOf<O> = O extends { parameters: { query: infer Q } } ? Q : void;

export const defineEndpoint = <O extends { responses: object }, Status extends keyof O['responses']>() =>
	endpoint<RequestOf<O>, JsonPayload<O['responses'][Status]>, QueryOf<O>>();
