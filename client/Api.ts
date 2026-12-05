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

export interface HolidayRequestDto {
  employeeUsername?: string | null;
  holidayRequestId?: string;
  userId?: string;
  accountType?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  /** @format decimal */
  requestedHours?: number;
  status?: string;
  comment?: string | null;
  /** @format date-time */
  createdAtUtc?: string;
  reviewedByUserId?: string | null;
  /** @format date-time */
  reviewedAtUtc?: string | null;
  reviewComment?: string | null;
  debtAuthorized?: boolean;
}

export interface RejectHolidayRequestRequestDto {
  reviewComment?: string | null;
  employee?: User;
}

export interface User {
  userId?: string;
  username?: string;
  email?: string;
  passwordHash?: string;
  role?: string;
}

export interface HolidayFundingPreviewDto {
  deduction?: HolidayDeductionPreviewDto;
  /** @format decimal */
  balanceAfterRequestHours?: number;
  requiresDebt?: boolean;
  /** @format decimal */
  peakDebtHours?: number;
  /** @format decimal */
  debtLimitHours?: number;
  recoveries?: HolidayDebtRecoveryDto[];
}

export interface HolidayDeductionPreviewDto {
  userId?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  /** @format int32 */
  workingDays?: number;
  /** @format decimal */
  totalHours?: number;
  days?: HolidayDeductionDayDto[];
}

export interface HolidayDeductionDayDto {
  /** @format date */
  date?: string;
  /** @format decimal */
  hours?: number;
}

export interface HolidayDebtRecoveryDto {
  /** @format date */
  recoveryDeadline?: string;
  /** @format decimal */
  projectedBalanceHours?: number;
}

export interface ApproveHolidayRequestRequestDto {
  authorizeDebt?: boolean;
  reviewComment?: string | null;
  employee?: User;
}

export interface HolidayCancellationRequestDto {
  employeeUsername?: string | null;
  /** @format date */
  holidayStartDate?: string | null;
  /** @format date */
  holidayEndDate?: string | null;
  holidayCancellationRequestId?: string;
  holidayRequestId?: string;
  userId?: string;
  reason?: string | null;
  status?: string;
  /** @format date-time */
  createdAtUtc?: string;
  reviewedByUserId?: string | null;
  /** @format date-time */
  reviewedAtUtc?: string | null;
  reviewComment?: string | null;
}

export interface ReviewHolidayCancellationRequestDto {
  reviewComment?: string | null;
  employee?: User;
  holiday?: HolidayRequest;
}

export interface HolidayRequest {
  holidayRequestId?: string;
  userId?: string;
  accountType?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  /** @format decimal */
  requestedHours?: number;
  status?: string;
  comment?: string | null;
  /** @format date-time */
  createdAtUtc?: string;
  reviewedByUserId?: string | null;
  /** @format date-time */
  reviewedAtUtc?: string | null;
  reviewComment?: string | null;
  debtAuthorized?: boolean;
  employee?: User;
}

export interface HolidayTransferRequestDto {
  employeeUsername?: string | null;
  holidayTransferRequestId?: string;
  userId?: string;
  sourceHolidayAccountId?: string;
  accountType?: string;
  destinationHolidayAccountId?: string | null;
  /** @format decimal */
  requestedHours?: number;
  reason?: string | null;
  status?: string;
  /** @format date-time */
  createdAtUtc?: string;
  writtenAgreementReference?: string | null;
  reviewedByUserId?: string | null;
  /** @format date-time */
  reviewedAtUtc?: string | null;
  reviewComment?: string | null;
}

export interface RejectHolidayTransferRequestDto {
  reviewComment?: string | null;
  employee?: User;
}

export interface ApproveHolidayTransferRequestDto {
  writtenAgreementReference?: string | null;
  reviewComment?: string | null;
  employee?: User;
}

export interface EmployeeAbsenceDto {
  employeeAbsenceId?: string;
  userId?: string;
  absenceType?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  /** @format decimal */
  absentHours?: number | null;
  accrualEligible?: boolean;
  comment?: string | null;
  recordedByUserId?: string;
  /** @format date-time */
  createdAtUtc?: string;
}

export interface CreateEmployeeAbsenceRequestDto {
  absenceType?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  /** @format decimal */
  absentHours?: number | null;
  comment?: string | null;
}

export interface GlobalRuleSetDto {
  globalRuleSetId?: string;
  name?: string;
  /** @format date */
  validFrom?: string;
  /** @format date */
  validUntil?: string | null;
  /** @format decimal */
  fullTimeWeeklyHours?: number;
  /** @format decimal */
  statutoryAnnualDays?: number;
  /** @format int32 */
  statutoryEarningStartMonth?: number;
  /** @format int32 */
  statutoryEarningStartDay?: number;
  /** @format int32 */
  statutoryUsageEndMonth?: number;
  /** @format int32 */
  statutoryUsageEndDay?: number;
  /** @format int32 */
  mainHolidayDays?: number;
  /** @format int32 */
  mainHolidayStartMonth?: number;
  /** @format int32 */
  mainHolidayStartDay?: number;
  /** @format int32 */
  mainHolidayEndMonth?: number;
  /** @format int32 */
  mainHolidayEndDay?: number;
  /** @format int32 */
  mainHolidayNoticeMonths?: number;
  /** @format int32 */
  otherHolidayNoticeMonths?: number;
  /** @format decimal */
  sixthWeekAnnualHours?: number;
  /** @format int32 */
  sixthWeekEarningStartMonth?: number;
  /** @format int32 */
  sixthWeekEarningStartDay?: number;
  /** @format int32 */
  sixthWeekUsageStartMonth?: number;
  /** @format int32 */
  sixthWeekUsageStartDay?: number;
  /** @format int32 */
  sixthWeekUsageEndMonth?: number;
  /** @format int32 */
  sixthWeekUsageEndDay?: number;
  /** @format int32 */
  maxStatutoryDebtDays?: number;
  holidayTransfersAllowed?: boolean;
  /** @format int32 */
  fifthWeekTransferDeadlineMonth?: number;
  /** @format int32 */
  fifthWeekTransferDeadlineDay?: number;
  /** @format int32 */
  sixthWeekTransferDeadlineMonth?: number;
  /** @format int32 */
  sixthWeekTransferDeadlineDay?: number;
}

export interface CreateGlobalRuleSetRequestDto {
  name?: string;
  /** @format date */
  validFrom?: string;
  /** @format decimal */
  fullTimeWeeklyHours?: number;
  /** @format decimal */
  statutoryAnnualDays?: number;
  /** @format int32 */
  statutoryEarningStartMonth?: number;
  /** @format int32 */
  statutoryEarningStartDay?: number;
  /** @format int32 */
  statutoryUsageEndMonth?: number;
  /** @format int32 */
  statutoryUsageEndDay?: number;
  /** @format int32 */
  mainHolidayDays?: number;
  /** @format int32 */
  mainHolidayStartMonth?: number;
  /** @format int32 */
  mainHolidayStartDay?: number;
  /** @format int32 */
  mainHolidayEndMonth?: number;
  /** @format int32 */
  mainHolidayEndDay?: number;
  /** @format int32 */
  mainHolidayNoticeMonths?: number;
  /** @format int32 */
  otherHolidayNoticeMonths?: number;
  /** @format decimal */
  sixthWeekAnnualHours?: number;
  /** @format int32 */
  sixthWeekEarningStartMonth?: number;
  /** @format int32 */
  sixthWeekEarningStartDay?: number;
  /** @format int32 */
  sixthWeekUsageStartMonth?: number;
  /** @format int32 */
  sixthWeekUsageStartDay?: number;
  /** @format int32 */
  sixthWeekUsageEndMonth?: number;
  /** @format int32 */
  sixthWeekUsageEndDay?: number;
  /** @format int32 */
  maxStatutoryDebtDays?: number;
  holidayTransfersAllowed?: boolean;
  /** @format int32 */
  fifthWeekTransferDeadlineMonth?: number;
  /** @format int32 */
  fifthWeekTransferDeadlineDay?: number;
  /** @format int32 */
  sixthWeekTransferDeadlineMonth?: number;
  /** @format int32 */
  sixthWeekTransferDeadlineDay?: number;
}

export interface UpdateGlobalRuleSetRequestDto {
  name?: string;
  /** @format decimal */
  fullTimeWeeklyHours?: number;
  /** @format decimal */
  statutoryAnnualDays?: number;
  /** @format int32 */
  statutoryEarningStartMonth?: number;
  /** @format int32 */
  statutoryEarningStartDay?: number;
  /** @format int32 */
  statutoryUsageEndMonth?: number;
  /** @format int32 */
  statutoryUsageEndDay?: number;
  /** @format int32 */
  mainHolidayDays?: number;
  /** @format int32 */
  mainHolidayStartMonth?: number;
  /** @format int32 */
  mainHolidayStartDay?: number;
  /** @format int32 */
  mainHolidayEndMonth?: number;
  /** @format int32 */
  mainHolidayEndDay?: number;
  /** @format int32 */
  mainHolidayNoticeMonths?: number;
  /** @format int32 */
  otherHolidayNoticeMonths?: number;
  /** @format decimal */
  sixthWeekAnnualHours?: number;
  /** @format int32 */
  sixthWeekEarningStartMonth?: number;
  /** @format int32 */
  sixthWeekEarningStartDay?: number;
  /** @format int32 */
  sixthWeekUsageStartMonth?: number;
  /** @format int32 */
  sixthWeekUsageStartDay?: number;
  /** @format int32 */
  sixthWeekUsageEndMonth?: number;
  /** @format int32 */
  sixthWeekUsageEndDay?: number;
  /** @format int32 */
  maxStatutoryDebtDays?: number;
  holidayTransfersAllowed?: boolean;
  /** @format int32 */
  fifthWeekTransferDeadlineMonth?: number;
  /** @format int32 */
  fifthWeekTransferDeadlineDay?: number;
  /** @format int32 */
  sixthWeekTransferDeadlineMonth?: number;
  /** @format int32 */
  sixthWeekTransferDeadlineDay?: number;
}

export interface HolidayAccountDto {
  holidayAccountId?: string;
  userId?: string;
  accountType?: string;
  /** @format date */
  earningPeriodStart?: string;
  /** @format date */
  earningPeriodEnd?: string;
  /** @format date */
  usagePeriodStart?: string;
  /** @format date */
  usagePeriodEnd?: string;
}

export interface PreviewHolidayDeductionRequestDto {
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
}

export interface HolidayAccountEntryDto {
  holidayAccountEntryId?: string;
  holidayAccountId?: string;
  /** @format date */
  effectiveDate?: string;
  entryType?: string;
  /** @format decimal */
  hours?: number;
  referenceId?: string | null;
  /** @format date-time */
  createdAtUtc?: string;
}

export interface HolidayBalanceOverviewDto {
  userId?: string;
  /** @format date */
  asOfDate?: string;
  /** @format date */
  projectionDate?: string;
  balances?: HolidayBalanceTypeOverviewDto[];
}

export interface HolidayBalanceTypeOverviewDto {
  accountType?: string;
  /** @format decimal */
  availableTodayHours?: number;
  /** @format decimal */
  earnedNotYetUsableHours?: number;
  /** @format decimal */
  approvedFutureHolidayHours?: number;
  /** @format decimal */
  projectedBalanceHours?: number;
  currentAccounts?: ProjectedHolidayAccountDto[];
  projectedAccounts?: ProjectedHolidayAccountDto[];
}

export interface ProjectedHolidayAccountDto {
  accountType?: string;
  /** @format date */
  earningPeriodStart?: string;
  /** @format date */
  earningPeriodEnd?: string;
  /** @format date */
  usagePeriodEnd?: string;
  /** @format decimal */
  earnedHours?: number;
  /** @format decimal */
  otherEntriesHours?: number;
  /** @format decimal */
  balanceHours?: number;
}

export interface SharedHolidayCalendarDto {
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  approvedHolidays?: EmployeeHolidayCalendarEntryDto[];
  nonWorkingDays?: HolidayDateDto[];
}

export interface EmployeeHolidayCalendarEntryDto {
  userId?: string;
  username?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
}

export interface HolidayDateDto {
  holidayDateId?: string;
  /** @format date */
  date?: string;
  name?: string;
  type?: string;
}

export interface CreateCompanyHolidayRequestDto {
  /** @format date */
  date?: string;
  name?: string;
}

export interface UpdateCompanyHolidayRequestDto {
  /** @format date */
  date?: string;
  name?: string;
}

export interface CreateHolidayRequestRequestDto {
  accountType?: string;
  /** @format date */
  startDate?: string;
  /** @format date */
  endDate?: string;
  comment?: string | null;
  employee?: User;
}

export interface ProjectedHolidayBalanceDto {
  userId?: string;
  accountType?: string;
  /** @format date */
  asOfDate?: string;
  /** @format decimal */
  totalHours?: number;
  accounts?: ProjectedHolidayAccountDto[];
}

export interface CreateHolidayCancellationRequestRequestDto {
  reason?: string | null;
  employee?: User;
  holiday?: HolidayRequest;
}

export interface HolidayTransferPreviewDto {
  sourceHolidayAccountId?: string;
  accountType?: string;
  /** @format date */
  transferDeadline?: string;
  /** @format decimal */
  projectedRemainingHours?: number;
  /** @format decimal */
  maximumTransferableHours?: number;
  transfersAllowed?: boolean;
}

export interface CreateHolidayTransferRequestRequestDto {
  sourceHolidayAccountId?: string;
  /** @format decimal */
  requestedHours?: number;
  reason?: string | null;
  employee?: User;
}

export interface RulePresetDto {
  rulePresetCode?: string;
  name?: string;
}

export interface RulePresetPeriodDto {
  rulePresetPeriodId?: string;
  rulePresetCode?: string;
  /** @format date */
  validFrom?: string;
  /** @format date */
  validUntil?: string | null;
}

export interface CreateRulePresetPeriodRequestDto {
  rulePresetCode?: string;
  /** @format date */
  validFrom?: string;
}

export interface UpdateRulePresetPeriodRequestDto {
  rulePresetCode?: string;
  /** @format date */
  validFrom?: string;
}

export interface LoginResponseDto {
  token?: string;
  user?: UserDto;
}

export interface UserDto {
  userId?: string;
  username?: string;
  email?: string;
  role?: string;
}

export interface LoginRequestDto {
  username?: string;
  password?: string;
}

export interface CreateUserRequestDto {
  password?: string;
  workingSchedule?: CreateWorkingScheduleRequestDto | null;
  username?: string;
  email?: string;
}

export interface CreateWorkingScheduleRequestDto {
  /** @format date */
  validFrom?: string;
  /** @format date */
  validUntil?: string | null;
  employmentType?: string;
  /** @format time */
  mondayFrom?: string | null;
  /** @format time */
  mondayTo?: string | null;
  /** @format time */
  tuesdayFrom?: string | null;
  /** @format time */
  tuesdayTo?: string | null;
  /** @format time */
  wednesdayFrom?: string | null;
  /** @format time */
  wednesdayTo?: string | null;
  /** @format time */
  thursdayFrom?: string | null;
  /** @format time */
  thursdayTo?: string | null;
  /** @format time */
  fridayFrom?: string | null;
  /** @format time */
  fridayTo?: string | null;
}

export interface UpdateUserRequestDto {
  password?: string | null;
  username?: string;
  email?: string;
}

export interface WorkingScheduleDto {
  workingScheduleId?: string;
  userId?: string;
  /** @format date */
  validFrom?: string;
  /** @format date */
  validUntil?: string | null;
  employmentType?: string;
  /** @format time */
  mondayFrom?: string | null;
  /** @format time */
  mondayTo?: string | null;
  /** @format time */
  tuesdayFrom?: string | null;
  /** @format time */
  tuesdayTo?: string | null;
  /** @format time */
  wednesdayFrom?: string | null;
  /** @format time */
  wednesdayTo?: string | null;
  /** @format time */
  thursdayFrom?: string | null;
  /** @format time */
  thursdayTo?: string | null;
  /** @format time */
  fridayFrom?: string | null;
  /** @format time */
  fridayTo?: string | null;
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
 * @title My Title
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
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestGetPendingRequests
     * @request GET:/api/HolidayRequest/review/pending
     * @secure
     */
    accountantHolidayRequestGetPendingRequests: (params: RequestParams = {}) =>
      this.request<HolidayRequestDto[], any>({
        path: `/api/HolidayRequest/review/pending`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestRejectRequest
     * @request POST:/api/HolidayRequest/review/{requestId}/reject
     * @secure
     */
    accountantHolidayRequestRejectRequest: (
      requestId: string,
      data: RejectHolidayRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestDto, any>({
        path: `/api/HolidayRequest/review/${requestId}/reject`,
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
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestGetFundingPreview
     * @request GET:/api/HolidayRequest/review/{requestId}/funding-preview
     * @secure
     */
    accountantHolidayRequestGetFundingPreview: (
      requestId: string,
      params: RequestParams = {},
    ) =>
      this.request<HolidayFundingPreviewDto, any>({
        path: `/api/HolidayRequest/review/${requestId}/funding-preview`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestApproveRequest
     * @request POST:/api/HolidayRequest/review/{requestId}/approve
     * @secure
     */
    accountantHolidayRequestApproveRequest: (
      requestId: string,
      data: ApproveHolidayRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestDto, any>({
        path: `/api/HolidayRequest/review/${requestId}/approve`,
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
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestGetPendingCancellations
     * @request GET:/api/HolidayRequest/review/cancellations/pending
     * @secure
     */
    accountantHolidayRequestGetPendingCancellations: (
      params: RequestParams = {},
    ) =>
      this.request<HolidayCancellationRequestDto[], any>({
        path: `/api/HolidayRequest/review/cancellations/pending`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestRejectCancellation
     * @request POST:/api/HolidayRequest/review/cancellations/{cancellationId}/reject
     * @secure
     */
    accountantHolidayRequestRejectCancellation: (
      cancellationId: string,
      data: ReviewHolidayCancellationRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayCancellationRequestDto, any>({
        path: `/api/HolidayRequest/review/cancellations/${cancellationId}/reject`,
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
     * @tags AccountantHolidayRequest
     * @name AccountantHolidayRequestApproveCancellation
     * @request POST:/api/HolidayRequest/review/cancellations/{cancellationId}/approve
     * @secure
     */
    accountantHolidayRequestApproveCancellation: (
      cancellationId: string,
      data: ReviewHolidayCancellationRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayCancellationRequestDto, any>({
        path: `/api/HolidayRequest/review/cancellations/${cancellationId}/approve`,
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
     * @tags AccountantHolidayTransfer
     * @name AccountantHolidayTransferGetPendingTransfers
     * @request GET:/api/HolidayTransfer/review/pending
     * @secure
     */
    accountantHolidayTransferGetPendingTransfers: (
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransferRequestDto[], any>({
        path: `/api/HolidayTransfer/review/pending`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags AccountantHolidayTransfer
     * @name AccountantHolidayTransferRejectTransfer
     * @request POST:/api/HolidayTransfer/review/{transferId}/reject
     * @secure
     */
    accountantHolidayTransferRejectTransfer: (
      transferId: string,
      data: RejectHolidayTransferRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransferRequestDto, any>({
        path: `/api/HolidayTransfer/review/${transferId}/reject`,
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
     * @tags AccountantHolidayTransfer
     * @name AccountantHolidayTransferApproveTransfer
     * @request POST:/api/HolidayTransfer/review/{transferId}/approve
     * @secure
     */
    accountantHolidayTransferApproveTransfer: (
      transferId: string,
      data: ApproveHolidayTransferRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransferRequestDto, any>({
        path: `/api/HolidayTransfer/review/${transferId}/approve`,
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
     * @tags EmployeeAbsence
     * @name EmployeeAbsenceRecordAbsence
     * @request POST:/api/EmployeeAbsence/user/{userId}
     * @secure
     */
    employeeAbsenceRecordAbsence: (
      userId: string,
      data: CreateEmployeeAbsenceRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<EmployeeAbsenceDto, any>({
        path: `/api/EmployeeAbsence/user/${userId}`,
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
     * @tags EmployeeAbsence
     * @name EmployeeAbsenceGetEmployeeAbsences
     * @request GET:/api/EmployeeAbsence/user/{userId}
     * @secure
     */
    employeeAbsenceGetEmployeeAbsences: (
      userId: string,
      params: RequestParams = {},
    ) =>
      this.request<EmployeeAbsenceDto[], any>({
        path: `/api/EmployeeAbsence/user/${userId}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags GlobalRuleSet
     * @name GlobalRuleSetGetRuleSets
     * @request GET:/api/GlobalRuleSet
     * @secure
     */
    globalRuleSetGetRuleSets: (params: RequestParams = {}) =>
      this.request<GlobalRuleSetDto[], any>({
        path: `/api/GlobalRuleSet`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags GlobalRuleSet
     * @name GlobalRuleSetCreateRuleSet
     * @request POST:/api/GlobalRuleSet
     * @secure
     */
    globalRuleSetCreateRuleSet: (
      data: CreateGlobalRuleSetRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<GlobalRuleSetDto, any>({
        path: `/api/GlobalRuleSet`,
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
     * @tags GlobalRuleSet
     * @name GlobalRuleSetGetApplicableRuleSet
     * @request GET:/api/GlobalRuleSet/applicable/{date}
     * @secure
     */
    globalRuleSetGetApplicableRuleSet: (
      date: string,
      params: RequestParams = {},
    ) =>
      this.request<GlobalRuleSetDto, any>({
        path: `/api/GlobalRuleSet/applicable/${date}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags GlobalRuleSet
     * @name GlobalRuleSetUpdateRuleSet
     * @request PUT:/api/GlobalRuleSet/{id}
     * @secure
     */
    globalRuleSetUpdateRuleSet: (
      id: string,
      data: UpdateGlobalRuleSetRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<GlobalRuleSetDto, any>({
        path: `/api/GlobalRuleSet/${id}`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags GlobalRuleSet
     * @name GlobalRuleSetDeleteRuleSet
     * @request DELETE:/api/GlobalRuleSet/{id}
     * @secure
     */
    globalRuleSetDeleteRuleSet: (id: string, params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/GlobalRuleSet/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccount
     * @name HolidayAccountGetMyAccounts
     * @request GET:/api/HolidayAccount/me
     * @secure
     */
    holidayAccountGetMyAccounts: (params: RequestParams = {}) =>
      this.request<HolidayAccountDto[], any>({
        path: `/api/HolidayAccount/me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccount
     * @name HolidayAccountGetEmployeeAccounts
     * @request GET:/api/HolidayAccount/user/{userId}
     * @secure
     */
    holidayAccountGetEmployeeAccounts: (
      userId: string,
      params: RequestParams = {},
    ) =>
      this.request<HolidayAccountDto[], any>({
        path: `/api/HolidayAccount/user/${userId}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccount
     * @name HolidayAccountPreviewDeduction
     * @request POST:/api/HolidayAccount/deduction-preview/user/{userId}
     * @secure
     */
    holidayAccountPreviewDeduction: (
      userId: string,
      data: PreviewHolidayDeductionRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayDeductionPreviewDto, any>({
        path: `/api/HolidayAccount/deduction-preview/user/${userId}`,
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
     * @tags HolidayAccount
     * @name HolidayAccountPostMonthlyAccrual
     * @request POST:/api/HolidayAccount/accrual/user/{userId}/{monthStart}
     * @secure
     */
    holidayAccountPostMonthlyAccrual: (
      userId: string,
      monthStart: string,
      params: RequestParams = {},
    ) =>
      this.request<HolidayAccountEntryDto[], any>({
        path: `/api/HolidayAccount/accrual/user/${userId}/${monthStart}`,
        method: "POST",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccount
     * @name HolidayAccountGetMyOverview
     * @request GET:/api/HolidayAccount/overview/me
     * @secure
     */
    holidayAccountGetMyOverview: (
      query?: {
        /** @format date */
        projectionDate?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<HolidayBalanceOverviewDto, any>({
        path: `/api/HolidayAccount/overview/me`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayAccount
     * @name HolidayAccountGetEmployeeOverview
     * @request GET:/api/HolidayAccount/overview/user/{userId}
     * @secure
     */
    holidayAccountGetEmployeeOverview: (
      userId: string,
      query?: {
        /** @format date */
        projectionDate?: string | null;
      },
      params: RequestParams = {},
    ) =>
      this.request<HolidayBalanceOverviewDto, any>({
        path: `/api/HolidayAccount/overview/user/${userId}`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayCalendar
     * @name HolidayCalendarGetCalendar
     * @request GET:/api/HolidayCalendar
     * @secure
     */
    holidayCalendarGetCalendar: (
      query?: {
        /** @format date */
        startDate?: string;
        /** @format date */
        endDate?: string;
      },
      params: RequestParams = {},
    ) =>
      this.request<SharedHolidayCalendarDto, any>({
        path: `/api/HolidayCalendar`,
        method: "GET",
        query: query,
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayDate
     * @name HolidayDateGetHolidays
     * @request GET:/api/HolidayDate/{year}
     * @secure
     */
    holidayDateGetHolidays: (year: number, params: RequestParams = {}) =>
      this.request<HolidayDateDto[], any>({
        path: `/api/HolidayDate/${year}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayDate
     * @name HolidayDateCreateCompanyHoliday
     * @request POST:/api/HolidayDate/company
     * @secure
     */
    holidayDateCreateCompanyHoliday: (
      data: CreateCompanyHolidayRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayDateDto, any>({
        path: `/api/HolidayDate/company`,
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
     * @tags HolidayDate
     * @name HolidayDateUpdateCompanyHoliday
     * @request PUT:/api/HolidayDate/company/{id}
     * @secure
     */
    holidayDateUpdateCompanyHoliday: (
      id: string,
      data: UpdateCompanyHolidayRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayDateDto, any>({
        path: `/api/HolidayDate/company/${id}`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayDate
     * @name HolidayDateDeleteCompanyHoliday
     * @request DELETE:/api/HolidayDate/company/{id}
     * @secure
     */
    holidayDateDeleteCompanyHoliday: (id: string, params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/HolidayDate/company/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequest
     * @name HolidayRequestPreviewRequest
     * @request POST:/api/HolidayRequest/preview
     * @secure
     */
    holidayRequestPreviewRequest: (
      data: CreateHolidayRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayDeductionPreviewDto, any>({
        path: `/api/HolidayRequest/preview`,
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
     * @tags HolidayRequest
     * @name HolidayRequestGetProjectedBalance
     * @request GET:/api/HolidayRequest/balance-preview/{accountType}/{date}
     * @secure
     */
    holidayRequestGetProjectedBalance: (
      accountType: string,
      date: string,
      params: RequestParams = {},
    ) =>
      this.request<ProjectedHolidayBalanceDto, any>({
        path: `/api/HolidayRequest/balance-preview/${accountType}/${date}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequest
     * @name HolidayRequestPreviewFunding
     * @request POST:/api/HolidayRequest/funding-preview
     * @secure
     */
    holidayRequestPreviewFunding: (
      data: CreateHolidayRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayFundingPreviewDto, any>({
        path: `/api/HolidayRequest/funding-preview`,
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
     * @tags HolidayRequest
     * @name HolidayRequestSubmitRequest
     * @request POST:/api/HolidayRequest/submit
     * @secure
     */
    holidayRequestSubmitRequest: (
      data: CreateHolidayRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayRequestDto, any>({
        path: `/api/HolidayRequest/submit`,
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
     * @tags HolidayRequest
     * @name HolidayRequestGetMyRequests
     * @request GET:/api/HolidayRequest/me
     * @secure
     */
    holidayRequestGetMyRequests: (params: RequestParams = {}) =>
      this.request<HolidayRequestDto[], any>({
        path: `/api/HolidayRequest/me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayRequest
     * @name HolidayRequestRequestCancellation
     * @request POST:/api/HolidayRequest/{requestId}/cancellation
     * @secure
     */
    holidayRequestRequestCancellation: (
      requestId: string,
      data: CreateHolidayCancellationRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayCancellationRequestDto, any>({
        path: `/api/HolidayRequest/${requestId}/cancellation`,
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
     * @tags HolidayRequest
     * @name HolidayRequestGetMyCancellations
     * @request GET:/api/HolidayRequest/cancellations/me
     * @secure
     */
    holidayRequestGetMyCancellations: (params: RequestParams = {}) =>
      this.request<HolidayCancellationRequestDto[], any>({
        path: `/api/HolidayRequest/cancellations/me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayTransfer
     * @name HolidayTransferPreviewTransfer
     * @request GET:/api/HolidayTransfer/preview/{sourceAccountId}
     * @secure
     */
    holidayTransferPreviewTransfer: (
      sourceAccountId: string,
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransferPreviewDto, any>({
        path: `/api/HolidayTransfer/preview/${sourceAccountId}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags HolidayTransfer
     * @name HolidayTransferSubmitTransfer
     * @request POST:/api/HolidayTransfer/submit
     * @secure
     */
    holidayTransferSubmitTransfer: (
      data: CreateHolidayTransferRequestRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<HolidayTransferRequestDto, any>({
        path: `/api/HolidayTransfer/submit`,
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
     * @tags HolidayTransfer
     * @name HolidayTransferGetMyTransfers
     * @request GET:/api/HolidayTransfer/me
     * @secure
     */
    holidayTransferGetMyTransfers: (params: RequestParams = {}) =>
      this.request<HolidayTransferRequestDto[], any>({
        path: `/api/HolidayTransfer/me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags RulePreset
     * @name RulePresetGetPresets
     * @request GET:/api/RulePreset
     * @secure
     */
    rulePresetGetPresets: (params: RequestParams = {}) =>
      this.request<RulePresetDto[], any>({
        path: `/api/RulePreset`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags RulePreset
     * @name RulePresetGetPresetPeriods
     * @request GET:/api/RulePreset/periods
     * @secure
     */
    rulePresetGetPresetPeriods: (params: RequestParams = {}) =>
      this.request<RulePresetPeriodDto[], any>({
        path: `/api/RulePreset/periods`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags RulePreset
     * @name RulePresetCreatePresetPeriod
     * @request POST:/api/RulePreset/periods
     * @secure
     */
    rulePresetCreatePresetPeriod: (
      data: CreateRulePresetPeriodRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<RulePresetPeriodDto, any>({
        path: `/api/RulePreset/periods`,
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
     * @tags RulePreset
     * @name RulePresetGetApplicablePreset
     * @request GET:/api/RulePreset/applicable/{date}
     * @secure
     */
    rulePresetGetApplicablePreset: (date: string, params: RequestParams = {}) =>
      this.request<RulePresetPeriodDto, any>({
        path: `/api/RulePreset/applicable/${date}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags RulePreset
     * @name RulePresetUpdatePresetPeriod
     * @request PUT:/api/RulePreset/periods/{id}
     * @secure
     */
    rulePresetUpdatePresetPeriod: (
      id: string,
      data: UpdateRulePresetPeriodRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<RulePresetPeriodDto, any>({
        path: `/api/RulePreset/periods/${id}`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags RulePreset
     * @name RulePresetDeletePresetPeriod
     * @request DELETE:/api/RulePreset/periods/{id}
     * @secure
     */
    rulePresetDeletePresetPeriod: (id: string, params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/RulePreset/periods/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags User
     * @name UserLogin
     * @request POST:/api/User/login
     */
    userLogin: (data: LoginRequestDto, params: RequestParams = {}) =>
      this.request<LoginResponseDto, any>({
        path: `/api/User/login`,
        method: "POST",
        body: data,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags User
     * @name UserMe
     * @request GET:/api/User/me
     * @secure
     */
    userMe: (params: RequestParams = {}) =>
      this.request<UserDto, any>({
        path: `/api/User/me`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags User
     * @name UserGetUsers
     * @request GET:/api/User/GetUsers
     * @secure
     */
    userGetUsers: (params: RequestParams = {}) =>
      this.request<UserDto[], any>({
        path: `/api/User/GetUsers`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags User
     * @name UserCreateUser
     * @request POST:/api/User/CreateUser
     * @secure
     */
    userCreateUser: (data: CreateUserRequestDto, params: RequestParams = {}) =>
      this.request<UserDto, any>({
        path: `/api/User/CreateUser`,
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
     * @tags User
     * @name UserUpdateUser
     * @request PUT:/api/User/{id}
     * @secure
     */
    userUpdateUser: (
      id: string,
      data: UpdateUserRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<UserDto, any>({
        path: `/api/User/${id}`,
        method: "PUT",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags User
     * @name UserDeleteUser
     * @request DELETE:/api/User/{id}
     * @secure
     */
    userDeleteUser: (id: string, params: RequestParams = {}) =>
      this.request<Blob, any>({
        path: `/api/User/${id}`,
        method: "DELETE",
        secure: true,
        ...params,
      }),

    /**
     * No description
     *
     * @tags WorkingSchedule
     * @name WorkingScheduleGetSchedules
     * @request GET:/api/WorkingSchedule/{userId}
     * @secure
     */
    workingScheduleGetSchedules: (userId: string, params: RequestParams = {}) =>
      this.request<WorkingScheduleDto[], any>({
        path: `/api/WorkingSchedule/${userId}`,
        method: "GET",
        secure: true,
        format: "json",
        ...params,
      }),

    /**
     * No description
     *
     * @tags WorkingSchedule
     * @name WorkingScheduleCreateSchedule
     * @request POST:/api/WorkingSchedule/{userId}
     * @secure
     */
    workingScheduleCreateSchedule: (
      userId: string,
      data: CreateWorkingScheduleRequestDto,
      params: RequestParams = {},
    ) =>
      this.request<WorkingScheduleDto, any>({
        path: `/api/WorkingSchedule/${userId}`,
        method: "POST",
        body: data,
        secure: true,
        type: ContentType.Json,
        format: "json",
        ...params,
      }),
  };
}
