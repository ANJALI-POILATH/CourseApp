describe('services', function () {
    var $httpBackend, $http, $window, $location, authService, courseService;

    beforeEach(module('courseApp'));

    beforeEach(inject(function (_$httpBackend_, _$http_, _$window_, _$location_, _authService_, _courseService_) {
        $httpBackend = _$httpBackend_;
        $http = _$http_;
        $window = _$window_;
        $location = _$location_;
        authService = _authService_;
        courseService = _courseService_;
        $window.sessionStorage.clear();
        // The router loads a view on startup; these tests do not care about it.
        $httpBackend.whenGET(/views\/.*/).respond(200, '');
    }));

    afterEach(function () {
        $httpBackend.verifyNoOutstandingExpectation();
        $window.sessionStorage.clear();
    });

    describe('authService', function () {
        it('stores the token and role after a successful login', function () {
            $httpBackend.expectPOST('api/auth/login').respond(200, { token: 'abc', name: 'Meera', role: 'Teacher' });

            authService.login({ email: 'm@example.com', password: 'x' });
            $httpBackend.flush();

            expect(authService.getToken()).toBe('abc');
            expect(authService.canManageCourses()).toBe(true);
        });

        it('stores nothing when login fails', function () {
            var failed = false;
            $httpBackend.expectPOST('api/auth/login').respond(401, { message: 'Invalid email or password.' });

            authService.login({}).catch(function () { failed = true; });
            $httpBackend.flush();

            expect(failed).toBe(true);
            expect(authService.isLoggedIn()).toBe(false);
        });
    });

    describe('courseService', function () {
        it('returns courses from the API', function () {
            var result;
            $httpBackend.expectGET('api/courses').respond(200, [{ courseId: 1 }]);

            courseService.getAll().then(function (response) { result = response.data; });
            $httpBackend.flush();

            expect(result.length).toBe(1);
        });

        it('uses the right verbs for create, update and delete', function () {
            $httpBackend.expectPOST('api/courses', { title: 'A' }).respond(201, {});
            $httpBackend.expectPUT('api/courses/5', { title: 'B' }).respond(200, {});
            $httpBackend.expectDELETE('api/courses/5').respond(204, '');

            courseService.create({ title: 'A' });
            courseService.update(5, { title: 'B' });
            courseService.remove(5);

            expect($httpBackend.flush).not.toThrow();
        });
    });

    describe('authInterceptor', function () {
        it('sends the JWT with requests', function () {
            $window.sessionStorage.setItem('token', 'abc');
            $httpBackend.expectGET('api/courses', function (headers) {
                return headers.Authorization === 'Bearer abc';
            }).respond(200, []);

            courseService.getAll();

            expect($httpBackend.flush).not.toThrow();
        });

        it('logs out and redirects when the token is rejected', function () {
            $window.sessionStorage.setItem('token', 'expired');
            $httpBackend.expectGET('api/courses').respond(401);

            courseService.getAll().catch(angular.noop);
            $httpBackend.flush();

            expect(authService.isLoggedIn()).toBe(false);
            expect($location.path()).toBe('/login');
        });
    });
});
