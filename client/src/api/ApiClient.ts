/* eslint-disable */
/* tslint:disable */
// @ts-nocheck
/*
 * ---------------------------------------------------------------
 * ## THIS FILE WAS GENERATED VIA SWAGGER-TYPESCRIPT-API        ##
 * ##                                                           ##
 * ## AUTHOR: acacode                                           ##
 * ## SOURCE: https://github.com/acacode/swagger-typescript-api ##
 * ---------------------------------------------------------------
 */

export interface HealthResponse {
  database: boolean;
}

export interface LoginResponse {
  token: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface MeResponse {
  /** @format guid */
  id: string;
  email: string;
  role: string;
}

export type HttpValidationProblemDetails = ProblemDetails & {
  errors?: Record<string, string[]>;
  [key: string]: any;
};

export interface ProblemDetails {
  type?: string | null;
  title?: string | null;
  /** @format int32 */
  status?: number | null;
  detail?: string | null;
  instance?: string | null;
  [key: string]: any;
}

export interface ChangePasswordRequest {
  oldPassword: string;
  newPassword: string;
}

export interface UserResponse {
  /** @format guid */
  id: string;
  email: string;
  role: string;
  active: boolean;
}

export interface CreateUserRequest {
  email: string;
  password: string;
  role: string;
}

export interface UpdateUserRequest {
  email: string;
  role: string;
  active: boolean;
}

export interface RuleResponse {
  /** @format guid */
  id: string;
  name: string;
  label: string;
  unit: string;
  explanation: string;
  /** @format decimal */
  value: number;
  /** @format date */
  startDate: string;
}

export interface DayOffResponse {
  /** @format date */
  date: string;
  name: string;
  /** @format guid */
  companyDayId?: string | null;
}

export interface CompanyDayRequest {
  /** @format date */
  date: string;
  name: string;
}

export interface EmployeeDetailsResponse {
  /** @format guid */
  userId: string;
  name: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate?: string | null;
  schedules: ScheduleResponse[];
}

export interface ScheduleResponse {
  /** @format date */
  startDate: string;
  /** @format decimal */
  monday: number;
  /** @format decimal */
  tuesday: number;
  /** @format decimal */
  wednesday: number;
  /** @format decimal */
  thursday: number;
  /** @format decimal */
  friday: number;
}

export interface EmployeeResponse {
  /** @format guid */
  userId: string;
  email: string;
  name?: string | null;
  /** @format date */
  startDate?: string | null;
  /** @format date */
  endDate?: string | null;
}

export interface EmployeeRequest {
  name: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate?: string | null;
}

export interface ScheduleRequest {
  /** @format date */
  startDate: string;
  /** @format decimal */
  monday: number;
  /** @format decimal */
  tuesday: number;
  /** @format decimal */
  wednesday: number;
  /** @format decimal */
  thursday: number;
  /** @format decimal */
  friday: number;
}

export interface BalanceResponse {
  account: string;
  /** @format date */
  periodStart: string;
  /** @format date */
  usableFrom: string;
  /** @format date */
  expires: string;
  /** @format decimal */
  earned: number;
  /** @format decimal */
  used: number;
  /** @format decimal */
  remaining: number;
}

export interface EmployeeBalancesResponse {
  /** @format guid */
  userId: string;
  name: string;
  balances: BalanceResponse[];
}

export interface EntryRequest {
  account: string;
  type: string;
  /** @format date */
  date: string;
  /** @format decimal */
  hours: number;
}

export interface RequestCheckResponse {
  /** @format decimal */
  hours: number;
  balancesAfter: BalanceResponse[];
  errors: string[];
  warnings: string[];
}

export interface NewRequest {
  account: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
}

export interface RequestResponse {
  /** @format guid */
  id: string;
  /** @format guid */
  userId: string;
  name: string;
  account: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
  /** @format decimal */
  hours: number;
  status: string;
  comment?: string | null;
}

export interface OverviewResponse {
  /** @format guid */
  userId: string;
  name: string;
  /** @format date */
  startDate: string;
  /** @format date */
  endDate: string;
  status: string;
}

export interface OverviewPerson {
  /** @format guid */
  userId: string;
  name: string;
}

export interface DecisionRequest {
  comment?: string | null;
}

export interface NewTransfer {
  /** @format date */
  periodStart: string;
  /** @format decimal */
  hours: number;
}

export interface TransferResponse {
  /** @format guid */
  id: string;
  /** @format guid */
  userId: string;
  name: string;
  /** @format date */
  periodStart: string;
  /** @format decimal */
  hours: number;
  status: string;
  comment?: string | null;
}

export type QueryParamsType = Record<string | number, any>;
export type ResponseFormat = keyof Omit<Body, "body" | "bodyUsed">;

export interface FullRequestParams extends Omit<RequestInit, "body"> {
  /** set parameter to `true` for call `securityWorker` for this request */
  secure?: boolean;
  /** request path */
  path: string;
  /** content type of request body */
  type?: ContentType;
  /** query params */
  query?: QueryParamsType;
  /** format of response (i.e. response.json() -> format: "json") */
  format?: ResponseFormat;
  /** request body */
  body?: unknown;
  /** base url */
  baseUrl?: string;
  /** request cancellation token */
  cancelToken?: CancelToken;
}

export type RequestParams = Omit<
  FullRequestParams,
  "body" | "method" | "query" | "path"
>;

export interface ApiConfig<SecurityDataType = unknown> {
  baseUrl?: string;
  baseApiParams?: Omit<RequestParams, "baseUrl" | "cancelToken" | "signal">;
  securityWorker?: (
    securityData: SecurityDataType | null,
  ) => Promise<RequestParams | void> | RequestParams | void;
  customFetch?: typeof fetch;
}

export interface HttpResponse<D extends unknown, E extends unknown = unknown>
  extends Response {
  data: D;
  error: E;
}

type CancelToken = Symbol | string | number;

export enum ContentType {
  Json = "application/json",
  JsonApi = "application/vnd.api+json",
  FormData = "multipart/form-data",
  UrlEncoded = "application/x-www-form-urlencoded",
  Text = "text/plain",
}

export class HttpClient<SecurityDataType = unknown> {
  public baseUrl: string = "http://localhost:5000";
  private securityData: SecurityDataType | null = null;
  private securityWorker?: ApiConfig<SecurityDataType>["securityWorker"];
  private abortControllers = new Map<CancelToken, AbortController>();
  private customFetch = (...fetchParams: Parameters<typeof fetch>) =>
    fetch(...fetchParams);

  private baseApiParams: RequestParams = {
    credentials: "same-origin",
    headers: {},
    redirect: "follow",
    referrerPolicy: "no-referrer",
  };

  constructor(apiConfig: ApiConfig<SecurityDataType> = {}) {
    Object.assign(this, apiConfig);
  }

  public setSecurityData = (data: SecurityDataType | null) => {
    this.securityData = data;
  };

  protected encodeQueryParam(key: string, value: any) {
    const encodedKey = encodeURIComponent(key);
    return `${encodedKey}=${encodeURIComponent(typeof value === "number" ? value : `${value}`)}`;
  }

  protected addQueryParam(query: QueryParamsType, key: string) {
    return this.encodeQueryParam(key, query[key]);
  }

  protected addArrayQueryParam(query: QueryParamsType, key: string) {
    const value = query[key];
    return value.map((v: any) => this.encodeQueryParam(key, v)).join("&");
  }

  protected toQueryString(rawQuery?: QueryParamsType): string {
    const query = rawQuery || {};
    const keys = Object.keys(query).filter(
      (key) => "undefined" !== typeof query[key],
    );
    return keys
      .map((key) =>
        Array.isArray(query[key])
          ? this.addArrayQueryParam(query, key)
          : this.addQueryParam(query, key),
      )
      .join("&");
  }

  protected addQueryParams(rawQuery?: QueryParamsType): string {
    const queryString = this.toQueryString(rawQuery);
    return queryString ? `?${queryString}` : "";
  }

  private contentFormatters: Record<ContentType, (input: any) => any> = {
    [ContentType.Json]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.JsonApi]: (input: any) =>
      input !== null && (typeof input === "object" || typeof input === "string")
        ? JSON.stringify(input)
        : input,
    [ContentType.Text]: (input: any) =>
      input !== null && typeof input !== "string"
        ? JSON.stringify(input)
        : input,
    [ContentType.FormData]: (input: any) => {
      if (input instanceof FormData) {
        return input;
      }

      return Object.keys(input || {}).reduce((formData, key) => {
        const property = input[key];
        formData.append(
          key,
          property instanceof Blob
            ? property
            : typeof property === "object" && property !== null
              ? JSON.stringify(property)
              : `${property}`,
        );
        return formData;
      }, new FormData());
    },
    [ContentType.UrlEncoded]: (input: any) => this.toQueryString(input),
  };

  protected mergeRequestParams(
    params1: RequestParams,
    params2?: RequestParams,
  ): RequestParams {
    return {
      ...this.baseApiParams,
      ...params1,
      ...(params2 || {}),
      headers: {
        ...(this.baseApiParams.headers || {}),
        ...(params1.headers || {}),
        ...((params2 && params2.headers) || {}),
      },
    };
  }

  protected createAbortSignal = (
    cancelToken: CancelToken,
  ): AbortSignal | undefined => {
    if (this.abortControllers.has(cancelToken)) {
      const abortController = this.abortControllers.get(cancelToken);
      if (abortController) {
        return abortController.signal;
      }
      return void 0;
    }

    const abortController = new AbortController();
    this.abortControllers.set(cancelToken, abortController);
    return abortController.signal;
  };

  public abortRequest = (cancelToken: CancelToken) => {
    const abortController = this.abortControllers.get(cancelToken);

    if (abortController) {
      abortController.abort();
      this.abortControllers.delete(cancelToken);
    }
  };

  public request = async <T = any, E = any>({
    body,
    secure,
    path,
    type,
    query,
    format,
    baseUrl,
    cancelToken,
    ...params
  }: FullRequestParams): Promise<HttpResponse<T, E>> => {
    const secureParams =
      ((typeof secure === "boolean" ? secure : this.baseApiParams.secure) &&
        this.securityWorker &&
        (await this.securityWorker(this.securityData))) ||
      {};
    const requestParams = this.mergeRequestParams(params, secureParams);
    const queryString = query && this.toQueryString(query);
    const payloadFormatter = this.contentFormatters[type || ContentType.Json];
    const responseFormat = format || requestParams.format;

    return this.customFetch(
      `${baseUrl || this.baseUrl || ""}${path}${queryString ? `?${queryString}` : ""}`,
      {
        ...requestParams,
        headers: {
          ...(requestParams.headers || {}),
          ...(type && type !== ContentType.FormData
            ? { "Content-Type": type }
            : {}),
        },
        signal:
          (cancelToken
            ? this.createAbortSignal(cancelToken)
            : requestParams.signal) || null,
        body:
          typeof body === "undefined" || body === null
            ? null
            : payloadFormatter(body),
      },
    ).then(async (response) => {
      const r = response as HttpResponse<T, E>;
      r.data = null as unknown as T;
      r.error = null as unknown as E;

      const responseToParse = responseFormat ? response.clone() : response;
      const data = !responseFormat
        ? r
        : await responseToParse[responseFormat]()
            .then((data) => {
              if (r.ok) {
                r.data = data;
              } else {
                r.error = data;
              }
              return r;
            })
            .catch((e) => {
              r.error = e;
              return r;
            });

      if (cancelToken) {
        this.abortControllers.delete(cancelToken);
      }

      if (!response.ok) throw data;
      return data;
    });
  };
}

/**
 * @title Absence Planner API
 * @version 1.0.0
 * @baseUrl http://localhost:5000
 */
export class Api<
  SecurityDataType extends unknown,
> extends HttpClient<SecurityDataType> {
  api = {
    /**
     * No description
     *
     * @name GetApiHealth
     * @request GET:/api/health
     * @secure
     */
    getApiHealth: (params: RequestParams = {}) =>
      this.request<HealthResponse, HealthResponse>({
        path: `/api/health`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiAuthLogin
     * @request POST:/api/auth/login
     * @secure
     */
    postApiAuthLogin: (data: LoginRequest, params: RequestParams = {}) =>
      this.request<LoginResponse, void>({
        path: `/api/auth/login`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiAuthMe
     * @request GET:/api/auth/me
     * @secure
     */
    getApiAuthMe: (params: RequestParams = {}) =>
      this.request<MeResponse, any>({
        path: `/api/auth/me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiAuthPassword
     * @request POST:/api/auth/password
     * @secure
     */
    postApiAuthPassword: (
      data: ChangePasswordRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/auth/password`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiUsersAll
     * @request GET:/api/users
     * @secure
     */
    getApiUsersAll: (params: RequestParams = {}) =>
      this.request<UserResponse[], any>({
        path: `/api/users`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiUsers
     * @request POST:/api/users
     * @secure
     */
    postApiUsers: (data: CreateUserRequest, params: RequestParams = {}) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/users`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiUsers
     * @request GET:/api/users/{id}
     * @secure
     */
    getApiUsers: (id: string, params: RequestParams = {}) =>
      this.request<UserResponse, void>({
        path: `/api/users/${id}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PutApiUsers
     * @request PUT:/api/users/{id}
     * @secure
     */
    putApiUsers: (
      id: string,
      data: UpdateUserRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/users/${id}`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiRules
     * @request GET:/api/rules
     * @secure
     */
    getApiRules: (params: RequestParams = {}) =>
      this.request<RuleResponse[], any>({
        path: `/api/rules`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiCalendar
     * @request GET:/api/calendar/{year}
     * @secure
     */
    getApiCalendar: (year: number, params: RequestParams = {}) =>
      this.request<DayOffResponse[], HttpValidationProblemDetails>({
        path: `/api/calendar/${year}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiCalendarCompanyDays
     * @request POST:/api/calendar/company-days
     * @secure
     */
    postApiCalendarCompanyDays: (
      data: CompanyDayRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/calendar/company-days`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name DeleteApiCalendarCompanyDays
     * @request DELETE:/api/calendar/company-days/{id}
     * @secure
     */
    deleteApiCalendarCompanyDays: (id: string, params: RequestParams = {}) =>
      this.request<void, void>({
        path: `/api/calendar/company-days/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiEmployees
     * @request GET:/api/employees/{userId}
     * @secure
     */
    getApiEmployees: (userId: string, params: RequestParams = {}) =>
      this.request<EmployeeDetailsResponse, void>({
        path: `/api/employees/${userId}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PutApiEmployees
     * @request PUT:/api/employees/{userId}
     * @secure
     */
    putApiEmployees: (
      userId: string,
      data: EmployeeRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/employees/${userId}`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiEmployeesAll
     * @request GET:/api/employees
     * @secure
     */
    getApiEmployeesAll: (params: RequestParams = {}) =>
      this.request<EmployeeResponse[], any>({
        path: `/api/employees`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiEmployeesSchedules
     * @request POST:/api/employees/{userId}/schedules
     * @secure
     */
    postApiEmployeesSchedules: (
      userId: string,
      data: ScheduleRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/employees/${userId}/schedules`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiBalances
     * @request GET:/api/balances/{userId}
     * @secure
     */
    getApiBalances: (userId: string, params: RequestParams = {}) =>
      this.request<BalanceResponse[], void>({
        path: `/api/balances/${userId}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiBalances2
     * @request GET:/api/balances
     * @secure
     */
    getApiBalances2: (params: RequestParams = {}) =>
      this.request<EmployeeBalancesResponse[], any>({
        path: `/api/balances`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiBalancesEntries
     * @request POST:/api/balances/{userId}/entries
     * @secure
     */
    postApiBalancesEntries: (
      userId: string,
      data: EntryRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/balances/${userId}/entries`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiRequestsCheck
     * @request POST:/api/requests/check
     * @secure
     */
    postApiRequestsCheck: (data: NewRequest, params: RequestParams = {}) =>
      this.request<RequestCheckResponse, void>({
        path: `/api/requests/check`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiRequests
     * @request POST:/api/requests
     * @secure
     */
    postApiRequests: (data: NewRequest, params: RequestParams = {}) =>
      this.request<RequestResponse, HttpValidationProblemDetails | void>({
        path: `/api/requests`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiRequests
     * @request GET:/api/requests
     * @secure
     */
    getApiRequests: (
      query: {
        /** @format date */
        from: string;
        /** @format date */
        to: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<OverviewResponse[], any>({
        path: `/api/requests`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiRequestsMine
     * @request GET:/api/requests/mine
     * @secure
     */
    getApiRequestsMine: (params: RequestParams = {}) =>
      this.request<RequestResponse[], any>({
        path: `/api/requests/mine`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiRequestsWithdraw
     * @request POST:/api/requests/{id}/withdraw
     * @secure
     */
    postApiRequestsWithdraw: (id: string, params: RequestParams = {}) =>
      this.request<void, HttpValidationProblemDetails | void>({
        path: `/api/requests/${id}/withdraw`,
        method: "POST",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiRequestsCancel
     * @request POST:/api/requests/{id}/cancel
     * @secure
     */
    postApiRequestsCancel: (id: string, params: RequestParams = {}) =>
      this.request<void, HttpValidationProblemDetails | void>({
        path: `/api/requests/${id}/cancel`,
        method: "POST",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiRequestsPeople
     * @request GET:/api/requests/people
     * @secure
     */
    getApiRequestsPeople: (
      query: {
        /** @format date */
        from: string;
        /** @format date */
        to: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<OverviewPerson[], any>({
        path: `/api/requests/people`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiRequestsPending
     * @request GET:/api/requests/pending
     * @secure
     */
    getApiRequestsPending: (params: RequestParams = {}) =>
      this.request<RequestResponse[], any>({
        path: `/api/requests/pending`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiRequestsApprove
     * @request POST:/api/requests/{id}/approve
     * @secure
     */
    postApiRequestsApprove: (
      id: string,
      data: DecisionRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails | void>({
        path: `/api/requests/${id}/approve`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiRequestsReject
     * @request POST:/api/requests/{id}/reject
     * @secure
     */
    postApiRequestsReject: (
      id: string,
      data: DecisionRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails | void>({
        path: `/api/requests/${id}/reject`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiTransfers
     * @request POST:/api/transfers
     * @secure
     */
    postApiTransfers: (data: NewTransfer, params: RequestParams = {}) =>
      this.request<void, HttpValidationProblemDetails>({
        path: `/api/transfers`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiTransfersMine
     * @request GET:/api/transfers/mine
     * @secure
     */
    getApiTransfersMine: (params: RequestParams = {}) =>
      this.request<TransferResponse[], any>({
        path: `/api/transfers/mine`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name GetApiTransfersPending
     * @request GET:/api/transfers/pending
     * @secure
     */
    getApiTransfersPending: (params: RequestParams = {}) =>
      this.request<TransferResponse[], any>({
        path: `/api/transfers/pending`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiTransfersApprove
     * @request POST:/api/transfers/{id}/approve
     * @secure
     */
    postApiTransfersApprove: (
      id: string,
      data: DecisionRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails | void>({
        path: `/api/transfers/${id}/approve`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),

    /**
     * No description
     *
     * @name PostApiTransfersReject
     * @request POST:/api/transfers/{id}/reject
     * @secure
     */
    postApiTransfersReject: (
      id: string,
      data: DecisionRequest,
      params: RequestParams = {},
    ) =>
      this.request<void, HttpValidationProblemDetails | void>({
        path: `/api/transfers/${id}/reject`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        ...params,
      }),
  };
}
